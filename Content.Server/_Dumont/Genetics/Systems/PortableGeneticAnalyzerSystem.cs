using System.Linq;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.Components.SolutionManager;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Body.Organ;
using Content.Shared.Genetics;
using Content.Shared.Genetics.Systems;
using Content.Shared.Genetics.UI;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Interaction;
using Content.Shared.Forensics.Components;
using Content.Shared.DoAfter;
using Content.Shared.Damage;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Server.Administration;
using Content.Shared.UserInterface;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Player;
using Robust.Shared.Log;
using Robust.Shared.IoC;
using Robust.Shared.Timing;

namespace Content.Server.Genetics.System;

/// <summary>
/// Read-only handheld view of the DNA modifier. It deliberately has its own
/// target instead of pretending to be a medical scanner, so using it never
/// edits or replaces the scanned entity.
/// </summary>
public sealed class PortableGeneticAnalyzerSystem : EntitySystem
{
    [Dependency] private readonly DnaClientSystem _dnaClient = default!;
    [Dependency] private readonly DnaModifierSystem _dnaModifier = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly ItemSlotsSystem _itemSlots = default!;
    [Dependency] private readonly SharedDnaModifierSystem _sharedDna = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly DnaModifierConsoleSystem _sequencing = default!;
    [Dependency] private readonly MarkingPrototypesIndexerSystem _appearanceIndex = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedSolutionContainerSystem _solutions = default!;
    [Dependency] private readonly QuickDialogSystem _quickDialog = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<PortableGeneticAnalyzerComponent, AfterInteractEvent>(OnAfterInteract);
        // Reuse the already network-registered genetics DoAfter event. A custom
        // event here can leave the server serializer without a type entry when
        // an old content assembly is still present in the release output.
        SubscribeLocalEvent<PortableGeneticAnalyzerComponent, DnaInjectorDoAfterEvent>(OnScanComplete);
        SubscribeLocalEvent<PortableGeneticAnalyzerComponent, AfterActivatableUIOpenEvent>(OnOpen);
        SubscribeLocalEvent<PortableGeneticAnalyzerComponent, ItemSlotButtonPressedEvent>(OnSlotPressed);
        SubscribeLocalEvent<PortableGeneticAnalyzerComponent, DnaModifierConsoleSaveServerEvent>(OnSave);
        SubscribeLocalEvent<PortableGeneticAnalyzerComponent, DnaModifierConsoleClearBufferEvent>(OnClearBuffer);
        SubscribeLocalEvent<PortableGeneticAnalyzerComponent, DnaModifierConsoleRenameBufferEvent>(OnRenameBuffer);
        SubscribeLocalEvent<PortableGeneticAnalyzerComponent, DnaModifierConsoleExportOnDiskEvent>(OnExportToDisk);
        SubscribeLocalEvent<PortableGeneticAnalyzerComponent, DnaModifierConsoleExportFromDiskEvent>(OnExportFromDisk);
        SubscribeLocalEvent<PortableGeneticAnalyzerComponent, DnaModifierConsoleClearDiskEvent>(OnClearDisk);
        SubscribeLocalEvent<PortableGeneticAnalyzerComponent, GeneticSelectMessage>(OnSelectGene);
    }

    private void OnAfterInteract(Entity<PortableGeneticAnalyzerComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target is not { } target || !HasDnaSample(target))
            return;

        if (!_doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, TimeSpan.FromSeconds(0.8),
                new DnaInjectorDoAfterEvent(), ent.Owner, target: target)
            {
                NeedHand = true,
                BreakOnMove = true,
                BreakOnDamage = true,
            }))
            return;

        args.Handled = true;
    }

    private void OnScanComplete(Entity<PortableGeneticAnalyzerComponent> ent, ref DnaInjectorDoAfterEvent args)
    {
        if (args.Cancelled || !args.Target.HasValue || !HasDnaSample(args.Target.Value))
            return;

        ent.Comp.Target = args.Target.Value;
        _audio.PlayPvs(new SoundPathSpecifier("/Audio/Items/Medical/healthscanner.ogg"), ent.Owner);
        _ui.OpenUi(ent.Owner, DnaModifierUiKey.Portable, args.User);
        Update(ent.Owner);
        // One more push on the next tick guarantees the freshly opened UI
        // receives the scanned state even if the first send raced with the
        // window opening on the client.
        Timer.Spawn(0, () =>
        {
            if (Deleted(ent.Owner))
                return;
            Update(ent.Owner);
        });
    }

    private void OnOpen(Entity<PortableGeneticAnalyzerComponent> ent, ref AfterActivatableUIOpenEvent args)
        => Update(ent.Owner);

    private void OnSlotPressed(Entity<PortableGeneticAnalyzerComponent> ent, ref ItemSlotButtonPressedEvent args)
    {
        if (args.SlotId != SharedDnaModifier.DiskSlotName)
            return;

        if (_itemSlots.TryGetSlot(ent.Owner, SharedDnaModifier.DiskSlotName, out var slot))
            _itemSlots.TryEject(ent.Owner, slot, null, out _, true);
        Update(ent.Owner);
    }

    private bool TryGetScan(EntityUid uid, out Entity<DnaModifierComponent> target)
    {
        target = default;
        if (!TryComp<PortableGeneticAnalyzerComponent>(uid, out var analyzer) || analyzer.Target is not { } targetUid)
            return false;
        if (!EntityManager.EntityExists(targetUid) || !TryComp(targetUid, out DnaModifierComponent? dna))
            return false;
        target = (targetUid, dna);
        return true;
    }

    private bool HasDnaSample(EntityUid uid)
    {
        if (TryGetOrganDna(uid, out _))
            return true;

        if (HasComp<DnaModifierComponent>(uid))
            return true;

        if (TryComp<DnaComponent>(uid, out var direct) && IsUsableDna(direct.DNA))
            return true;

        if (TryComp<ForensicsComponent>(uid, out var forensics) && forensics.DNAs.Any(entry => IsUsableDna(entry.Item1)))
            return true;

        return HasDnaInSolutions(uid);
    }

    private bool IsUsableDna(string? dna)
        => !string.IsNullOrWhiteSpace(dna) && dna != Loc.GetString("forensics-dna-unknown");

    private bool HasDnaInSolutions(EntityUid uid)
    {
        if (!TryComp<SolutionContainerManagerComponent>(uid, out var manager))
            return false;

        foreach (var containerName in manager.Containers)
        {
            if (!_solutions.TryGetSolution(uid, containerName, out _, out var solution))
                continue;
            foreach (var reagent in solution.Contents)
            {
                if (reagent.Reagent.Data?.OfType<DnaData>().Any(data => IsUsableDna(data.DNA)) == true)
                    return true;
            }
        }

        return false;
    }

    private bool TryGetSampleDna(EntityUid uid, out string dna)
    {
        if (TryGetOrganDna(uid, out dna))
            return true;

        if (TryComp<DnaComponent>(uid, out var direct) && IsUsableDna(direct.DNA))
        {
            dna = direct.DNA!;
            return true;
        }

        if (TryComp<ForensicsComponent>(uid, out var forensics) && forensics.DNAs.Any(entry => IsUsableDna(entry.Item1)))
        {
            // Gibbed organs and blood traces retain the source DNA in the
            // forensics record. Prefer the newest trace when several exist.
            dna = forensics.DNAs.Where(entry => IsUsableDna(entry.Item1))
                .OrderByDescending(entry => entry.Item2).First().Item1;
            return true;
        }

        if (TryComp<SolutionContainerManagerComponent>(uid, out var manager))
        {
            foreach (var containerName in manager.Containers)
            {
                if (!_solutions.TryGetSolution(uid, containerName, out _, out var solution))
                    continue;
                foreach (var reagent in solution.Contents)
                {
                    var sample = reagent.Reagent.Data?.OfType<DnaData>().FirstOrDefault(data => IsUsableDna(data.DNA));
                    if (sample is not null)
                    {
                        dna = sample.DNA;
                        return true;
                    }
                }
            }
        }

        dna = string.Empty;
        return false;
    }

    private bool TryGetGeneticSample(EntityUid uid, out EnzymeInfo sample, out string dna)
    {
        sample = default!;
        dna = string.Empty;

        // Prefer the profile snapshotted when the organ was removed. If the
        // donor is still available, use its direct reference before searching
        // by DNA, since clones can share a DNA string but have different profiles.
        if (TryGetOrganDna(uid, out var organDna) && TryComp<OrganComponent>(uid, out var organ))
        {
            dna = organDna;
            if (TryComp<ForensicsComponent>(uid, out var organForensics) &&
                organForensics.GeneticSamples.TryGetValue(organDna, out var savedOrganSample) &&
                HasGeneticProfile(savedOrganSample))
            {
                sample = (EnzymeInfo) savedOrganSample.Clone();
                return true;
            }

            if ((organ.Body ?? organ.OriginalBody) is { } donor)
            {
                // Always re-read the live appearance before creating the sample;
                // the donor's initial capture can be stale.
                if (TryComp<DnaModifierComponent>(donor, out var donorModifier))
                    _dnaModifier.RefreshUniqueIdentifiers(new Entity<DnaModifierComponent>(donor, donorModifier));

                if (_dnaModifier.CreateGeneticSample(donor) is { } donorSample && HasGeneticProfile(donorSample))
                {
                    sample = (EnzymeInfo) donorSample.Clone();
                    return true;
                }
            }
        }

        if (TryComp<DnaModifierComponent>(uid, out var modifier))
        {
            // Always re-read the live appearance before copying the stored
            // identifiers out as a fresh sample.
            _dnaModifier.RefreshUniqueIdentifiers(new Entity<DnaModifierComponent>(uid, modifier));

            sample = new EnzymeInfo
            {
                SampleName = MetaData(uid).EntityName,
                Identifier = _dnaModifier.CloneUniqueIdentifiers(modifier.UniqueIdentifiers),
                Info = _dnaModifier.CloneEnzymesPrototypes(modifier.EnzymesPrototypes)
            };
            if (TryComp<DnaComponent>(uid, out var directDna) && IsUsableDna(directDna.DNA))
                dna = directDna.DNA!;
            if (HasGeneticProfile(sample))
                return true;
        }

        if (!TryGetSampleDna(uid, out dna))
            return false;

        if (TryComp<ForensicsComponent>(uid, out var forensics) &&
            forensics.GeneticSamples.TryGetValue(dna, out var forensicSample))
        {
            sample = (EnzymeInfo) forensicSample.Clone();
            if (HasGeneticProfile(sample))
                return true;
        }

        if (TryGetSolutionGeneticSample(uid, dna, out var solutionSample))
        {
            sample = solutionSample;
            return true;
        }

        // Older blood and forensic traces only carry the DNA string. If their
        // source is still present, recover its current Wega profile by DNA.
        var query = EntityQueryEnumerator<DnaComponent, DnaModifierComponent>();
        while (query.MoveNext(out var source, out var dnaComp, out var sourceModifier))
        {
            if (dnaComp.DNA != dna)
                continue;

            // Always re-read the live appearance before recovering the source's
            // profile; the initial capture can be stale.
            _dnaModifier.RefreshUniqueIdentifiers(new Entity<DnaModifierComponent>(source, sourceModifier));

            sample = new EnzymeInfo
            {
                SampleName = MetaData(source).EntityName,
                Identifier = _dnaModifier.CloneUniqueIdentifiers(sourceModifier.UniqueIdentifiers),
                Info = _dnaModifier.CloneEnzymesPrototypes(sourceModifier.EnzymesPrototypes)
            };
            return sample.Identifier is not null || sample.Info is { Count: > 0 };
        }

        return false;
    }

    private bool TryGetOrganDna(EntityUid uid, out string dna)
    {
        dna = string.Empty;
        if (!TryComp<OrganComponent>(uid, out var organ))
            return false;

        var donor = organ.Body ?? organ.OriginalBody;
        if (donor is not { } donorUid || !EntityManager.EntityExists(donorUid) ||
            !TryComp<DnaComponent>(donorUid, out var donorDna) || !IsUsableDna(donorDna.DNA))
            return false;

        dna = donorDna.DNA!;
        return true;
    }

    private static bool HasGeneticProfile(EnzymeInfo profile)
        => profile.Identifier is not null || profile.Info is { Count: > 0 };

    private bool TryGetSolutionGeneticSample(EntityUid uid, string dna, out EnzymeInfo sample)
    {
        sample = default!;
        if (!TryComp<SolutionContainerManagerComponent>(uid, out var manager))
            return false;

        foreach (var containerName in manager.Containers)
        {
            if (!_solutions.TryGetSolution(uid, containerName, out _, out var solution))
                continue;

            foreach (var reagent in solution.Contents)
            {
                var data = reagent.Reagent.Data?.OfType<DnaData>().FirstOrDefault(entry => entry.DNA == dna);
                if (data?.GeneticSample is not { } geneticSample || !HasGeneticProfile(geneticSample))
                    continue;

                sample = (EnzymeInfo) geneticSample.Clone();
                return true;
            }
        }

        return false;
    }

    private void OnSave(Entity<PortableGeneticAnalyzerComponent> ent, ref DnaModifierConsoleSaveServerEvent args)
    {
        if (args.CurrentSection is < 1 or > 3 || ent.Comp.Target is not { } targetUid ||
            !TryGetGeneticSample(targetUid, out var profile, out _) ||
            !TryComp<DnaClientComponent>(ent.Owner, out var client))
            return;

        var data = new EnzymeInfo
        {
            SampleName = string.IsNullOrWhiteSpace(profile.SampleName) ? MetaData(targetUid).EntityName : profile.SampleName
        };
        switch (args.CurrentType)
        {
            case 1: // EU only
                data.Identifier = _dnaModifier.CloneUniqueIdentifiers(profile.Identifier);
                break;
            case 2: // EU + EE
                data.Identifier = _dnaModifier.CloneUniqueIdentifiers(profile.Identifier);
                data.Info = _dnaModifier.CloneEnzymesPrototypes(profile.Info);
                break;
            case 3: // EE only
                data.Info = _dnaModifier.CloneEnzymesPrototypes(profile.Info);
                break;
            default:
                return;
        }

        if ((args.CurrentType == 1 && data.Identifier is null) ||
            (args.CurrentType == 2 && (data.Identifier is null || data.Info is not { Count: > 0 })) ||
            (args.CurrentType == 3 && data.Info is not { Count: > 0 }))
            return;

        _dnaClient.TryAddToBuffer((ent.Owner, client), args.CurrentSection, data);
        Update(ent.Owner);
    }

    private void OnClearBuffer(Entity<PortableGeneticAnalyzerComponent> ent, ref DnaModifierConsoleClearBufferEvent args)
    {
        if (args.Index is < 1 or > 3 || !TryComp<DnaClientComponent>(ent.Owner, out var client))
            return;

        _dnaClient.TryClearBuffer((ent.Owner, client), args.Index);
        Update(ent.Owner);
    }

    private void OnRenameBuffer(Entity<PortableGeneticAnalyzerComponent> ent, ref DnaModifierConsoleRenameBufferEvent args)
    {
        var index = args.Index;
        var user = args.Actor;
        var analyzer = ent.Owner;
        if (index is < 1 or > 3 || !TryComp<DnaClientComponent>(analyzer, out var client) ||
            !_dnaClient.TryGetBufferData((analyzer, client), index, out var data) ||
            !TryComp<ActorComponent>(user, out var actor))
            return;

        _quickDialog.OpenDialog(actor.PlayerSession, Loc.GetString("dna-modifier-button-rename"), "",
            (string name) =>
            {
                var finalName = string.IsNullOrWhiteSpace(name) ? data.SampleName : name;
                if (!EntityManager.EntityExists(analyzer) || !EntityManager.EntityExists(user))
                    return;

                var analyzerPosition = _transform.GetWorldPosition(analyzer);
                var userPosition = _transform.GetWorldPosition(user);
                if ((userPosition - analyzerPosition).Length() > 3f ||
                    !TryComp<DnaClientComponent>(analyzer, out var currentClient))
                    return;

                _dnaClient.TryRenameBuffer((analyzer, currentClient), index, finalName);
                Update(analyzer);
            });
    }

    private void OnExportToDisk(Entity<PortableGeneticAnalyzerComponent> ent, ref DnaModifierConsoleExportOnDiskEvent args)
    {
        if (args.Index is < 1 or > 3 || !TryComp<DnaClientComponent>(ent.Owner, out var client) ||
            !_dnaClient.TryGetBufferData((ent.Owner, client), args.Index, out var data) || data == null ||
            !_itemSlots.TryGetSlot(ent.Owner, SharedDnaModifier.DiskSlotName, out var slot) || slot.Item is not { } disk)
            return;

        _sharedDna.TrySaveInDisk(disk, data);
        Update(ent.Owner);
    }

    private void OnExportFromDisk(Entity<PortableGeneticAnalyzerComponent> ent, ref DnaModifierConsoleExportFromDiskEvent args)
    {
        if (args.Index is < 1 or > 3 || !TryComp<DnaClientComponent>(ent.Owner, out var client) ||
            !_itemSlots.TryGetSlot(ent.Owner, SharedDnaModifier.DiskSlotName, out var slot) || slot.Item is not { } disk ||
            !_sharedDna.TryGetDataFromDisk(disk, out var data) || data == null)
            return;

        _dnaClient.TryAddToBufferDisk((ent.Owner, client), args.Index, data);
        Update(ent.Owner);
    }

    private void OnClearDisk(Entity<PortableGeneticAnalyzerComponent> ent, ref DnaModifierConsoleClearDiskEvent args)
    {
        if (_itemSlots.TryGetSlot(ent.Owner, SharedDnaModifier.DiskSlotName, out var slot) && slot.Item is { } disk)
            _sharedDna.TryClearDiskData(disk);
        Update(ent.Owner);
    }

    private void OnSelectGene(Entity<PortableGeneticAnalyzerComponent> ent, ref GeneticSelectMessage args)
    {
        if (TryGetScan(ent.Owner, out var target))
            _sequencing.TrySelectPortableGene(ent.Owner, target.Owner, args.Actor, args.Number);
        Update(ent.Owner);
    }

    private void OnSubmitGene(Entity<PortableGeneticAnalyzerComponent> ent, ref GeneticSubmitMessage args)
    {
        if (TryGetScan(ent.Owner, out var target))
            _sequencing.TrySubmitPortableGene(ent.Owner, target.Owner, args.Actor, args.Token, args.Answer);
        Update(ent.Owner);
    }

    private void Update(EntityUid uid)
    {
        if (!_ui.HasUi(uid, DnaModifierUiKey.Portable))
            return;

        var state = BuildState(uid);
        _ui.SetUiState(uid, DnaModifierUiKey.Portable, state);
    }

    private DnaModifierBoundUserInterfaceState BuildState(EntityUid analyzer)
    {
        EntityUid? target = null;
        UniqueIdentifiersData? unique = null;
        List<EnzymesPrototypeInfo>? enzymes = null;
        var name = string.Empty;
        var status = string.Empty;
        var species = string.Empty;
        var dna = string.Empty;
        var health = -1f;
        var damageSegments = new List<HealthBarSegment>();

        if (TryGetScan(analyzer, out var scanned))
        {
            target = scanned.Owner;
            name = MetaData(scanned).EntityName;
            if (TryGetGeneticSample(scanned.Owner, out var profile, out var scannedDna))
            {
                unique = profile.Identifier;
                enzymes = profile.Info;
                dna = GeneticSequence.ToNitrogenBases(scannedDna);
                if (!string.IsNullOrWhiteSpace(profile.SampleName))
                    name = profile.SampleName;
            }
            status = string.Empty;
            if (TryComp<HumanoidAppearanceComponent>(scanned, out var humanoid))
                species = humanoid.Species.ToString();
            if (string.IsNullOrWhiteSpace(dna) && TryComp<DnaComponent>(scanned, out var dnaComp))
                dna = GeneticSequence.ToNitrogenBases(dnaComp.DNA ?? string.Empty);
        }
        else if (TryComp<PortableGeneticAnalyzerComponent>(analyzer, out var portable) &&
                 portable.Target is { } sample && TryGetSampleDna(sample, out var sampleDna))
        {
            target = sample;
            name = MetaData(sample).EntityName;
            dna = GeneticSequence.ToNitrogenBases(sampleDna);
            if (TryGetGeneticSample(sample, out var profile, out _))
            {
                unique = profile.Identifier;
                enzymes = profile.Info;
                if (!string.IsNullOrWhiteSpace(profile.SampleName))
                    name = profile.SampleName;
            }
        }

        if (target is { } healthTarget)
        {
            health = 1f;
            if (TryComp<DamageableComponent>(healthTarget, out var damage) &&
                TryComp<MobThresholdsComponent>(healthTarget, out var mobThresholds))
            {
                FixedPoint2 deathHealth = FixedPoint2.Zero;
                foreach (var threshold in mobThresholds.Thresholds)
                {
                    if (threshold.Value == MobState.Dead)
                    {
                        deathHealth = threshold.Key;
                        break;
                    }
                }

                if (deathHealth > FixedPoint2.Zero)
                {
                    var maxHealth = deathHealth.Float();
                    health = Math.Clamp(1f - damage.TotalDamage.Float() / maxHealth, 0f, 1f);
                    foreach (var (type, amount) in damage.Damage.DamageDict)
                    {
                        if (amount <= FixedPoint2.Zero)
                            continue;

                        damageSegments.Add(new HealthBarSegment
                        {
                            DamageType = type,
                            Fraction = amount.Float() / maxHealth,
                        });
                    }
                }
            }
        }

        var genes = new List<GeneticGeneState>();
        // Crafted genes are hidden until their recipe is completed, matching
        // the console grid. The handheld must not advertise a block that the
        // sequencing menu refuses to open.
        var recipeResults = _prototypes.EnumeratePrototypes<GeneticRecipePrototype>()
            .Select(recipe => recipe.Result)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var gene in enzymes?.OrderBy(g => g.EnzymesPrototypeId == "Species") ?? Enumerable.Empty<EnzymesPrototypeInfo>())
        {
            var discovered = _sequencing.IsGeneDiscovered(gene.EnzymesPrototypeId);
            if (recipeResults.Contains(gene.EnzymesPrototypeId) && !discovered)
                continue;

            var label = discovered ? gene.EnzymesPrototypeId : "???";
            if (discovered && _prototypes.TryIndex<StructuralEnzymesPrototype>(label, out var proto))
                label = string.IsNullOrWhiteSpace(proto.Abbreviation) ? proto.Name : proto.Abbreviation;
            genes.Add(new GeneticGeneState
            {
                Number = gene.Order,
                Name = label,
                Discovered = discovered,
                Active = gene.Active,
                Dormant = gene.Dormant
            });
        }

        EnzymeInfo? diskData = null;
        var hasDisk = false;
        if (_itemSlots.TryGetSlot(analyzer, SharedDnaModifier.DiskSlotName, out var diskSlot) && diskSlot.Item is { } disk)
        {
            hasDisk = true;
            _sharedDna.TryGetDataFromDisk(disk, out diskData);
        }

        var buffers = new Dictionary<int, EnzymeInfo?>();
        if (TryComp<DnaClientComponent>(analyzer, out var client))
            for (var i = 1; i <= 3; i++)
                if (_dnaClient.TryGetBufferData((analyzer, client), i, out var buffer))
                    buffers[i] = buffer;

        var appearanceFields = unique is null
            ? new List<string>()
            : AppearanceGene.Fields.Where(field => field == AppearanceGene.Name ||
                AppearanceGene.Get(unique, field) is { Length: > 0 }).ToList();
        // Hide fields the scanned species cannot use, the same way the console
        // does (reptilians cannot have hair, for example).
        var supportedFields = new List<string>();
        if (target is { } appearanceTarget && TryComp<HumanoidAppearanceComponent>(appearanceTarget, out var targetAppearance))
        {
            supportedFields = AppearanceGene.SupportedFields(
                targetAppearance.Species, _prototypes, _appearanceIndex.GetAllMarkingPrototypes());
            appearanceFields = appearanceFields.Where(supportedFields.Contains).ToList();
        }

        // Same header instability score as the console, for the scanned body.
        var instability = target is { } instTarget && TryComp<DnaModifierComponent>(instTarget, out var instComp)
            ? instComp.Instability
            : 0;

        var state = new DnaModifierBoundUserInterfaceState(
            GetNetEntity(analyzer), unique, enzymes, diskData, name, status, dna, species,
            health, damageSegments, false, null, true, hasDisk, buffers, null, TimeSpan.Zero, TimeSpan.Zero,
            target is { } body ? GetNetEntity(body) : null, portable: true)
        {
            Genes = genes,
            AppearanceFields = appearanceFields,
            SupportedAppearanceFields = supportedFields,
            SubjectInstability = instability,
            Puzzle = _sequencing.GetPortablePuzzle(analyzer, target)
        };

        // The portable window is read-only, but its character preview still
        // needs the same marking lists and selections as the console. Without
        // them the style rows fall back to sliders and the preview drops the
        // body markings (horns, chest details, tails...).
        if (target is { } previewTarget &&
            TryComp<HumanoidAppearanceComponent>(previewTarget, out var previewAppearance) &&
            unique is { } appearanceData)
        {
            var optionCache = new Dictionary<MarkingCategories, List<MarkingPrototypeInfo>>();
            List<MarkingPrototypeInfo> OptionsFor(string field)
            {
                if (AppearanceGene.MarkingCategoryOfField(field) is not { } category)
                    return new List<MarkingPrototypeInfo>();

                if (!optionCache.TryGetValue(category, out var options))
                    optionCache[category] = options = MarkingOptions(previewAppearance.Species, category).ToList();

                return options;
            }

            foreach (var field in AppearanceGene.Fields.Where(field => field.EndsWith("Style", StringComparison.Ordinal)))
                state.AppearanceOptions[field] = OptionsFor(field)
                    .Select(marking => marking.MarkingPrototypeId)
                    .Prepend(string.Empty)
                    .ToList();

            foreach (var field in AppearanceGene.Fields.Where(field =>
                         field.EndsWith("Style", StringComparison.Ordinal) ||
                         AppearanceGene.IsMarkingStyleField(field)))
            {
                state.AppearanceSelections[field] =
                    MatchMarking(OptionsFor(field), AppearanceGene.Get(appearanceData, field));
            }

            state.AppearanceMarkingSlots = MarkingSlotLimits(previewAppearance.Species);
        }

        return state;
    }

    private IEnumerable<MarkingPrototypeInfo> MarkingOptions(string species, MarkingCategories category)
    {
        return _appearanceIndex.GetAllMarkingPrototypes().Where(info =>
        {
            var proto = _prototypes.Index<MarkingPrototype>(info.MarkingPrototypeId);
            return proto.MarkingCategory == category &&
                (proto.SpeciesRestrictions == null || proto.SpeciesRestrictions.Contains(species));
        });
    }

    private static string MatchMarking(IEnumerable<MarkingPrototypeInfo> options, string[]? style)
    {
        if (style is not { Length: 3 })
            return string.Empty;

        return options.FirstOrDefault(marking => marking.HexValue.SequenceEqual(style))?.MarkingPrototypeId
            ?? string.Empty;
    }

    private Dictionary<string, int> MarkingSlotLimits(string species)
    {
        var limits = new Dictionary<string, int>();
        if (!_prototypes.TryIndex<SpeciesPrototype>(species, out var speciesProto) ||
            !_prototypes.TryIndex(speciesProto.MarkingPoints, out var pointsProto))
            return limits;

        foreach (var (colorGroup, _) in AppearanceGene.MarkingLayerGroups)
        {
            if (AppearanceGene.MarkingCategoryOfColorGroup(colorGroup) is not { } category)
                continue;

            limits[colorGroup] = pointsProto.Points.TryGetValue(category, out var points)
                ? Math.Clamp(points.Points, 0, AppearanceGene.MaxMarkingLayers)
                : AppearanceGene.MaxMarkingLayers;
        }

        return limits;
    }
}

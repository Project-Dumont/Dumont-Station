// SPDX-License-Identifier: AGPL-3.0-or-later
// Sequencing, round discovery and recipes adapted from Trauma Station genetics.
using System.Linq;
using Content.Server.Medical.Components;
using Content.Server.Radio.EntitySystems;
using Content.Server.Research.Systems;
using Content.Shared.Damage;
using Content.Shared.GameTicking;
using Content.Shared.Genetics;
using Content.Shared.Genetics.Systems;
using Content.Shared.Genetics.UI;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Research.Components;
using Robust.Shared.Timing;

namespace Content.Server.Genetics.System;

public sealed partial class DnaModifierConsoleSystem
{
    [Dependency] private readonly StructuralEnzymesIndexerSystem _geneIndex = default!;
    [Dependency] private readonly MarkingPrototypesIndexerSystem _appearanceIndex = default!;
    [Dependency] private readonly ResearchSystem _research = default!;
    [Dependency] private readonly RadioSystem _radio = default!;

    // Answers and undiscovered identities stay on the server. The discovery
    // set itself lives in DnaModifierSystem so activation can enforce it.
    private readonly Dictionary<string, string> _geneAnswers = new();
    private readonly Dictionary<(EntityUid, string), string> _geneClues = new();
    private readonly Dictionary<EntityUid, PendingSequence> _pendingSequences = new();
    private readonly Dictionary<EntityUid, string> _geneticStatus = new();
    // Separate channel for the Combine tab: success reports which block
    // received the activated gene without touching the sequencing status.
    private readonly Dictionary<EntityUid, string> _combineStatus = new();
    // Active 10 second combination reactions, keyed by console. The result is
    // only applied when the timer expires; the tab renders the progress bar
    // from the BUI state pushed while this entry exists.
    private readonly Dictionary<EntityUid, PendingCombine> _pendingCombines = new();
    // Tracks the last body whose stored identifiers were refreshed, so a new
    // scan re-reads the live appearance without stomping mid-session edits.
    private readonly Dictionary<EntityUid, EntityUid?> _lastScannedBodies = new();
    private int _sequenceToken;

    private sealed class PendingSequence
    {
        public required EntityUid Subject;
        public required EntityUid User;
        public required GeneticPuzzleState State;
        public required string Answer;
        public List<EnzymesPrototypeInfo>? Structural;
        public string? Gene;
        public string? Field;
        public string[]? Fields;
        public UniqueIdentifiersData? Appearance;
    }

    private sealed class PendingCombine
    {
        public required EntityUid Subject;
        public required EntityUid User;
        // Result prototype id, or null when the chosen pair has no recipe.
        public string? Result;
        public TimeSpan Start;
        public TimeSpan End;
        public TimeSpan NextUpdate;
    }

    private void InitializeSequencing()
    {
        SubscribeLocalEvent<DnaModifierConsoleComponent, GeneticSelectMessage>(OnSelectGene);
        SubscribeLocalEvent<DnaModifierConsoleComponent, GeneticToggleMessage>(OnToggleGene);
        SubscribeLocalEvent<DnaModifierConsoleComponent, GeneticRevealAllMessage>(OnRevealAllGenes);
        SubscribeLocalEvent<DnaModifierConsoleComponent, GeneticSubmitMessage>(OnSubmitSequence);
        SubscribeLocalEvent<DnaModifierConsoleComponent, GeneticAppearanceMessage>(OnSelectAppearance);
        SubscribeLocalEvent<DnaModifierConsoleComponent, GeneticAppearanceGroupMessage>(OnSelectAppearanceGroup);
        SubscribeLocalEvent<DnaModifierConsoleComponent, GeneticBufferAppearanceMessage>(OnSelectBufferAppearance);
        SubscribeLocalEvent<DnaModifierConsoleComponent, GeneticCombineMessage>(OnCombineGenes);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ =>
        {
            _geneAnswers.Clear();
            _geneClues.Clear();
            _dnaModifier.ClearDiscoveredGenes();
            _pendingSequences.Clear();
            _geneticStatus.Clear();
            _combineStatus.Clear();
            _pendingCombines.Clear();
            _lastScannedBodies.Clear();
        });
    }

    private bool TrySubject(EntityUid console, DnaModifierConsoleComponent component,
        out Entity<DnaModifierComponent> subject)
    {
        subject = default;
        if (!_powerReceiverSystem.IsPowered(console) ||
            component.GeneticScanner is not { } scannerId ||
            !TryComp<MedicalScannerComponent>(scannerId, out var scanner) ||
            !Transform(scannerId).Coordinates.TryDistance(EntityManager, Transform(console).Coordinates, out var distance) ||
            distance > component.MaxDistance ||
            scanner.BodyContainer.ContainedEntity is not { } body ||
            !TryComp<DnaModifierComponent>(body, out var dna))
            return false;
        subject = (body, dna);
        return true;
    }

    private EnzymesPrototypeInfo? FindGene(Entity<DnaModifierComponent> subject, int number)
        => subject.Comp.EnzymesPrototypes?.FirstOrDefault(g => g.Order == number);

    private bool IsDiscovered(string id) => _dnaModifier.IsGeneDiscovered(id);

    public bool IsGeneDiscovered(string id) => IsDiscovered(id);

    public GeneticPuzzleState? GetPortablePuzzle(EntityUid analyzer, EntityUid? subject)
    {
        return subject is { } target && _pendingSequences.TryGetValue(analyzer, out var pending) &&
            pending.Subject == target ? pending.State : null;
    }

    public void TrySelectPortableGene(EntityUid analyzer, EntityUid subjectUid, EntityUid user, int number)
    {
        if (!TryComp<DnaModifierComponent>(subjectUid, out var dna) ||
            dna.EnzymesPrototypes?.FirstOrDefault(g => g.Order == number) is not { } gene ||
            IsDiscovered(gene.EnzymesPrototypeId))
            return;

        var id = gene.EnzymesPrototypeId;
        if (!_geneAnswers.TryGetValue(id, out var answer))
            _geneAnswers[id] = answer = GeneticSequence.Generate(_random, GeneticSequence.StructuralPairs);
        if (!_geneClues.TryGetValue((subjectUid, id), out var clue))
        {
            clue = gene.Active
                ? GeneticSequence.HideStructuralFacilitated(_random, answer)
                : GeneticSequence.HideStructural(_random, answer, Difficulty(id));
            _geneClues[(subjectUid, id)] = clue;
        }
        _pendingSequences[analyzer] = new PendingSequence
        {
            Subject = subjectUid,
            User = user,
            Gene = id,
            Answer = answer,
            State = new GeneticPuzzleState
            {
                Token = ++_sequenceToken,
                Title = $"{gene.Order} : ???",
                Original = clue,
                // The handheld analyzer can inspect an unknown gene, while
                // the console remains the only place where sequence gaps can
                // be edited and submitted.
                ReadOnly = true
            }
        };
    }

    public bool TrySubmitPortableGene(EntityUid analyzer, EntityUid subjectUid, EntityUid user, int token, string answer)
    {
        if (!_pendingSequences.TryGetValue(analyzer, out var pending) || pending.Subject != subjectUid ||
            pending.User != user || pending.State.Token != token || pending.Gene is not { } id)
            return false;
        _pendingSequences.Remove(analyzer);
        // Recipe results are never obtained from sequencing, even if a client
        // bypasses the read-only puzzle and sends a crafted answer.
        if (IsRecipeResult(id))
            return false;
        if (!GeneticSequence.Validate(pending.State.Original, answer, pending.Answer))
            return false;

        // Portable analysis may discover a gene, but it must not mutate the
        // scanned entity; activation stays a console operation. DiscoverGene
        // still refuses recipe results.
        return _dnaModifier.DiscoverGene(id);
    }

    // Resolve the recipe set fresh on every use. Caching it can keep an empty
    // set if the call happens before the prototypes finish loading or after a
    // reload, which would let recipe results bypass every lock below.
    public bool IsRecipeResult(string id) => _prototypeManager
        .EnumeratePrototypes<GeneticRecipePrototype>().Any(recipe => recipe.Result == id);
    // Structural enzyme prototypes use Trauma's original hidden-position
    // difficulty. Active genes get the facilitated three-to-four-gap puzzle.
    private int Difficulty(string id) => _prototypeManager.TryIndex<StructuralEnzymesPrototype>(id, out var proto)
        ? Math.Clamp(proto.Difficulty, 2, GeneticSequence.StructuralPairs * 2)
        : GeneticSequence.StructuralPairs;
    private string GeneName(string id)
    {
        if (id == StructuralEnzymesIndexerSystem.SpeciesGene)
            return Loc.GetString("dna-gene-species");
        if (!_prototypeManager.TryIndex<StructuralEnzymesPrototype>(id, out var proto))
            return id;
        return !string.IsNullOrEmpty(proto.Abbreviation) ? proto.Abbreviation :
            !string.IsNullOrEmpty(proto.Name) ? proto.Name : id;
    }

    private void PopulateSequencingState(Entity<DnaModifierConsoleComponent> console, DnaModifierBoundUserInterfaceState state)
    {
        state.GeneticStatus = _geneticStatus.GetValueOrDefault(console, string.Empty);
        // Combine results surface only inside the Combine tab.
        state.CombineStatus = _combineStatus.GetValueOrDefault(console, string.Empty);
        // Mirror the running reaction into the state so the tab can render the
        // progress bar (and resume it if the window is reopened mid-reaction).
        if (_pendingCombines.TryGetValue(console, out var combine))
        {
            var total = (combine.End - combine.Start).TotalSeconds;
            var remaining = (combine.End - _timing.CurTime).TotalSeconds;
            state.CombineInProgress = true;
            state.CombineProgress = total <= 0
                ? 1f
                : Math.Clamp(1f - (float) (remaining / total), 0f, 1f);
            state.CombineRemaining = Math.Max(0f, (float) remaining);
        }
        if (!TrySubject(console, console.Comp, out var subject))
        {
            _pendingSequences.Remove(console);
            return;
        }
        // The organism instability of the scanned body is reported in the
        // window header, above the tabs.
        state.SubjectInstability = subject.Comp.Instability;
        var genes = (subject.Comp.EnzymesPrototypes ?? new())
            .OrderBy(g => g.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene)
            .ThenBy(g => g.Order);
        foreach (var gene in genes)
        {
            var known = IsDiscovered(gene.EnzymesPrototypeId);
            state.Genes.Add(new GeneticGeneState
            {
                Number = gene.Order,
                Name = known ? GeneName(gene.EnzymesPrototypeId) : "???",
                Discovered = known,
                Active = _dnaModifier.IsGeneActive(subject, gene),
                Dormant = gene.Dormant
            });
        }
        if (_pendingSequences.TryGetValue(console, out var pending))
        {
            if (pending.Subject == subject.Owner)
                state.Puzzle = pending.State;
            else
                _pendingSequences.Remove(console);
        }
        if (subject.Comp.UniqueIdentifiers is not { } appearance ||
            !TryComp<HumanoidAppearanceComponent>(subject, out var humanoidAppearance))
            return;
        // Fields the species cannot use at all are hidden from the EU tab,
        // mirroring the character editor (reptilians cannot have hair, for
        // example, because their marking points set Hair to zero).
        var supportedFields = AppearanceGene.SupportedFields(
            humanoidAppearance.Species, _prototypeManager, _appearanceIndex.GetAllMarkingPrototypes());
        state.SupportedAppearanceFields = supportedFields;
        state.AppearanceFields = supportedFields
            .Where(f => f == AppearanceGene.Name || AppearanceGene.Get(appearance, f)?.Length == 3)
            .ToList();
        // Marking options depend only on the category, so each category is
        // enumerated once and shared by all its layer slots. Only the base
        // style field carries the list; the client reuses it for slots 2-6.
        var optionCache = new Dictionary<MarkingCategories, List<MarkingPrototypeInfo>>();
        List<MarkingPrototypeInfo> OptionsFor(string field)
        {
            if (AppearanceGene.MarkingCategoryOfField(field) is not { } category)
                return new List<MarkingPrototypeInfo>();

            if (!optionCache.TryGetValue(category, out var options))
                optionCache[category] = options = GetMarkingOptions(humanoidAppearance.Species, category).ToList();

            return options;
        }

        foreach (var field in AppearanceGene.Fields.Where(f => f.EndsWith("Style", StringComparison.Ordinal)))
            state.AppearanceOptions[field] = OptionsFor(field).Select(m => m.MarkingPrototypeId).Prepend(string.Empty).ToList();
        // The applied marking of every slot lets the UI preselect the layer
        // stored in the DNA instead of defaulting to "none".
        foreach (var field in AppearanceGene.Fields.Where(IsStyleField))
            state.AppearanceSelections[field] = MatchMarking(OptionsFor(field), AppearanceGene.Get(appearance, field));
        state.AppearanceMarkingSlots = GetMarkingSlotLimits(humanoidAppearance.Species);
    }

    /// <summary>Maps a stored style hex value back to the marking prototype
    /// the options list uses, so the UI can preselect it.</summary>
    private static string MatchMarking(IEnumerable<MarkingPrototypeInfo> options, string[]? style)
    {
        if (style is not { Length: 3 })
            return string.Empty;

        return options.FirstOrDefault(m => m.HexValue.SequenceEqual(style))?.MarkingPrototypeId ?? string.Empty;
    }

    private void OnSelectGene(EntityUid uid, DnaModifierConsoleComponent component, GeneticSelectMessage args)
    {
        if (!TrySubject(uid, component, out var subject) || FindGene(subject, args.Number) is not { } gene ||
            IsDiscovered(gene.EnzymesPrototypeId))
            return;
        var id = gene.EnzymesPrototypeId;
        if (!_geneAnswers.TryGetValue(id, out var answer))
            _geneAnswers[id] = answer = GeneticSequence.Generate(_random, GeneticSequence.StructuralPairs);
        if (!_geneClues.TryGetValue((subject, id), out var clue))
        {
            clue = gene.Active
                ? GeneticSequence.HideStructuralFacilitated(_random, answer)
                : GeneticSequence.HideStructural(_random, answer, Difficulty(id));
            _geneClues[(subject, id)] = clue;
        }
        _pendingSequences[uid] = new PendingSequence
        {
            Subject = subject, User = args.Actor, Gene = id, Answer = answer,
            State = new GeneticPuzzleState
            {
                Token = ++_sequenceToken,
                Title = $"{gene.Order} : ???",
                Original = clue,
                // Recipe results still open their sequencing view, but the X
                // gaps are read-only so the gene cannot be sequenced directly.
                // Only the combine tab can unlock a crafted result.
                ReadOnly = IsRecipeResult(id)
            }
        };
        UpdateUserInterface(uid, component);
    }

    private void OnToggleGene(EntityUid uid, DnaModifierConsoleComponent component, GeneticToggleMessage args)
    {
        if (_timing.CurTime < component.LastGeneToggleTime + TimeSpan.FromSeconds(5))
            return;
        if (!TrySubject(uid, component, out var subject) || FindGene(subject, args.Number) is not { } gene || !IsDiscovered(gene.EnzymesPrototypeId))
            return;
        component.LastGeneToggleTime = _timing.CurTime;
        // A manual toggle changes only the selected block. Recipe replacement
        // rules are applied by the combine operation, not by a button click.
        var wasActive = _dnaModifier.IsGeneActive(subject, gene);
        _dnaModifier.SetGeneActive(subject, gene, !wasActive, removeReplaced: false);

        // Species toggles replace the scanned body. Resolve the new subject
        // before charging damage or reading its gene state.
        if (!wasActive && TrySubject(uid, component, out var updatedSubject))
            subject = updatedSubject;

        // Turning a gene on has the same activation cost as sequencing it.
        // Deactivating is free.
        if (!wasActive && _dnaModifier.IsGeneActive(subject, gene))
            ApplySequenceDamage(subject.Owner, 0, 1);
        UpdateUserInterface(uid, component);
    }

    private void OnRevealAllGenes(EntityUid uid, DnaModifierConsoleComponent component, GeneticRevealAllMessage args)
    {
        if (!TrySubject(uid, component, out var subject))
            return;

        // Testing control: ordinary genes only. Species and recipe results stay
        // out, and DiscoverGene refuses the latter even if this loop changes.
        foreach (var gene in subject.Comp.EnzymesPrototypes ?? new())
        {
            if (gene.EnzymesPrototypeId != StructuralEnzymesIndexerSystem.SpeciesGene &&
                !IsRecipeResult(gene.EnzymesPrototypeId))
                _dnaModifier.DiscoverGene(gene.EnzymesPrototypeId);
        }

        UpdateUserInterface(uid, component);
        Timer.Spawn(0, () =>
        {
            if (!Exists(subject.Owner))
                return;

            _dnaModifier.ActivateAllGenes(subject);
            UpdateUserInterface(uid, component);
        });
    }

    private void OnSubmitSequence(EntityUid uid, DnaModifierConsoleComponent component, GeneticSubmitMessage args)
    {
        if (!TrySubject(uid, component, out var subject) ||
            !_pendingSequences.TryGetValue(uid, out var pending) || pending.Subject != subject.Owner ||
            pending.User != args.Actor || pending.State.Token != args.Token)
            return;
        // Consume attempts before applying damage, rewards or polymorphing. No replay rewards.
        _pendingSequences.Remove(uid);
        // The client renders a recipe puzzle read-only, but a modified client
        // could still send GeneticSubmitMessage with the deduced answer.
        if (pending.Gene is { } recipeId && IsRecipeResult(recipeId))
        {
            _geneticStatus[uid] = Loc.GetString("dna-sequence-failed");
            _audio.PlayPvs(component.CombineFailureSound, uid);
            UpdateUserInterface(uid, component);
            return;
        }
        if (!GeneticSequence.Validate(pending.State.Original, args.Answer, pending.Answer))
        {
            // Show the failed reaction where the scanned body is located, so
            // the smoke is visible even when the console is away from it.
            Spawn("GeneticSequenceSmoke", Transform(subject.Owner).Coordinates);
            // Failing either sequencing menu has the same biological cost.
            // The old EE reaction also irradiated the subject; that extra
            // Radiation damage was removed.
            ApplySequenceDamage(subject.Owner, 5, 3);
            _geneticStatus[uid] = Loc.GetString("dna-sequence-failed");
            // Use the same feedback as a failed combination, for both EU and EE.
            _audio.PlayPvs(component.CombineFailureSound, uid);
            UpdateUserInterface(uid, component);
            return;
        }
        string? activatedGeneStatus = null;
        if (pending.Appearance is { } appearance && subject.Comp.UniqueIdentifiers is { } current)
        {
            // Merge only the chosen field, so another edit never gets reverted by a stale snapshot.
            if (pending.Fields is { } fields)
            {
                foreach (var field in fields)
                    AppearanceGene.Copy(appearance, current, field);
            }
            else if (pending.Field is { } field)
                AppearanceGene.Copy(appearance, current, field);
            else
                subject.Comp.UniqueIdentifiers = appearance.Clone();
            _dnaModifier.ChangeDna(subject, 0);
            if (pending.Structural != null)
                _dnaModifier.ChangeDna(subject, new EnzymeInfo { Info = pending.Structural });
            component.LastSubjectInjectTime = _timing.CurTime;
            // Editing a live subject's appearance is intentionally harmful.
            // The cost is applied once per successfully solved appearance puzzle.
            _damage.TryChangeDamage(subject, new DamageSpecifier
            {
                DamageDict = { { "Poison", 2.5 }, { "Genetic", 0.2 } }
            }, ignoreResistances: true, canBeCancelled: false, ignoreBlockers: true, canMiss: false);
            Dirty(subject);
        }
        else if (pending.Gene is { } id && _dnaModifier.DiscoverGene(id))
        {
            if (TryComp<ResearchClientComponent>(uid, out var client) && client.Server is { } server)
            {
                var points = Difficulty(id) * 500;
                _research.ModifyServerPoints(server, points);
                _popup.PopupEntity(Loc.GetString("dna-sequence-research-reward", ("points", points)), uid, pending.User);
                _radio.SendRadioMessage(uid,
                    Loc.GetString("dna-sequence-research-radio", ("gene", GeneName(id)), ("points", points)),
                    "Science", uid, escapeMarkup: false);
            }
            var gene = subject.Comp.EnzymesPrototypes?.FirstOrDefault(g => g.EnzymesPrototypeId == id);
            if (gene != null)
            {
                var wasActive = _dnaModifier.IsGeneActive(subject, gene);
                _dnaModifier.SetGeneActive(subject, gene, true);
                // A species activation can replace the scanned body with its
                // upper form. Re-resolve before charging damage.
                if (!wasActive && TrySubject(uid, component, out var updatedSubject))
                    subject = updatedSubject;
                // Activating a gene is biologically costly. Charge only the
                // real inactive -> active transition, and only if the gene
                // actually accepted the activation (conflicts/requirements
                // can still refuse it).
                if (!wasActive && _dnaModifier.IsGeneActive(subject, gene))
                    ApplySequenceDamage(subject.Owner, 0, 1);
                activatedGeneStatus = Loc.GetString("dna-sequence-gene-activated",
                    ("number", gene.Order), ("gene", GeneName(id)));
            }
        }
        _geneticStatus[uid] = activatedGeneStatus ?? Loc.GetString("dna-sequence-success");
        // Use the same feedback as a successful combination, for both EU and EE.
        _audio.PlayPvs(component.CombineSuccessSound, uid);
        UpdateUserInterface(uid, component);
    }

    private IEnumerable<MarkingPrototypeInfo> GetMarkingOptions(EntityUid subject, string field)
    {
        if (!TryComp<HumanoidAppearanceComponent>(subject, out var appearance))
            return Array.Empty<MarkingPrototypeInfo>();
        // Handles the extra layer slots too ("HeadAccessoryStyle2" belongs to
        // the same marking category as the base field).
        if (AppearanceGene.MarkingCategoryOfField(field) is not { } category)
            return Array.Empty<MarkingPrototypeInfo>();
        return GetMarkingOptions(appearance.Species, category);
    }

    private IEnumerable<MarkingPrototypeInfo> GetMarkingOptions(string species, MarkingCategories category)
    {
        return _appearanceIndex.GetAllMarkingPrototypes().Where(m =>
        {
            var proto = _prototypeManager.Index<MarkingPrototype>(m.MarkingPrototypeId);
            return proto.MarkingCategory == category &&
                (proto.SpeciesRestrictions == null || proto.SpeciesRestrictions.Contains(species));
        });
    }

    /// <summary>Style fields that receive a list of markings (hair, beard and
    /// the layered categories, including their extra slots).</summary>
    private static bool IsStyleField(string field)
        => field.EndsWith("Style", StringComparison.Ordinal) || AppearanceGene.IsMarkingStyleField(field);

    /// <summary>
    /// How many stacked layers each marking group accepts for this species,
    /// mirroring the character editor: the marking point budget is the cap,
    /// and categories the species does not limit fall back to the DNA cap.
    /// </summary>
    private Dictionary<string, int> GetMarkingSlotLimits(string species)
    {
        var limits = new Dictionary<string, int>();
        if (!_prototypeManager.TryIndex<SpeciesPrototype>(species, out var speciesProto) ||
            !_prototypeManager.TryIndex(speciesProto.MarkingPoints, out var pointsProto))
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

    private void OnSelectAppearance(EntityUid uid, DnaModifierConsoleComponent component, GeneticAppearanceMessage args)
    {
        if (!TrySubject(uid, component, out var subject) || subject.Comp.UniqueIdentifiers is not { } current || !AppearanceGene.Exists(args.Field))
            return;
        // Reject impossible fields for the species (e.g. hair on a reptilian)
        // even if a modified client tries to send them.
        if (TryComp<HumanoidAppearanceComponent>(subject, out var humanoid) &&
            !AppearanceGene.IsFieldAvailableForSpecies(args.Field, humanoid.Species, _prototypeManager,
                _appearanceIndex.GetAllMarkingPrototypes()))
            return;
        var selected = current.Clone();
        if (args.Field == AppearanceGene.Name)
        {
            var name = args.Value.Trim();
            if (name.Length is < 1 or > 64 || name.Any(char.IsControl))
                return;
            selected.EntityName = name;
        }
        else if (IsStyleField(args.Field))
        {
            var marking = GetMarkingOptions(subject, args.Field).FirstOrDefault(m => m.MarkingPrototypeId == args.Value);
            if (marking == null && args.Value.Length != 0)
                return;
            AppearanceGene.Set(selected, args.Field, marking?.HexValue ?? new[] { "0", "0", "0" });
        }
        else if (!TrySetAppearanceValue(selected, args.Field, args.Value))
            return;
        BeginAppearance(uid, component, subject, args.Actor, selected, args.Field);
    }

    private void OnSelectAppearanceGroup(EntityUid uid, DnaModifierConsoleComponent component,
        GeneticAppearanceGroupMessage args)
    {
        if (!TrySubject(uid, component, out var subject) || subject.Comp.UniqueIdentifiers is not { } current ||
            args.Fields.Length == 0 || args.Fields.Length != args.Values.Length)
            return;

        var selected = current.Clone();
        for (var i = 0; i < args.Fields.Length; i++)
        {
            var field = args.Fields[i];
            var isDimension = field is nameof(UniqueIdentifiersData.Height) or nameof(UniqueIdentifiersData.Width);
            if ((!IsRgbField(field) && !isDimension) || !TrySetAppearanceValue(selected, field, args.Values[i]))
                return;
        }

        BeginAppearance(uid, component, subject, args.Actor, selected, null, args.Fields);
    }

    private static bool IsRgbField(string field)
        => field.Length > 1 && field.Contains("Color", StringComparison.Ordinal) &&
           field[^1] is 'R' or 'G' or 'B';

    private static bool TrySetAppearanceValue(UniqueIdentifiersData selected, string field, string rawValue)
    {
        if (!int.TryParse(rawValue, out var value))
            return false;

        string encoded;
        if (field == nameof(UniqueIdentifiersData.Gender))
        {
            if (value is < 0 or > 2) return false;
            encoded = value switch { 0 => "573", 1 => "677", _ => "879" };
        }
        else if (field == nameof(UniqueIdentifiersData.SkinTone))
        {
            if (value is < 0 or > 100) return false;
            encoded = value == 100 ? "100" : "0" + value.ToString("D2");
        }
        else if (field is nameof(UniqueIdentifiersData.Height) or nameof(UniqueIdentifiersData.Width))
        {
            if (value is < 50 or > 200) return false;
            encoded = value.ToString("D3");
        }
        else
        {
            if (value is < 0 or > 255 || !IsRgbField(field)) return false;
            encoded = value.ToString("X2") + "0";
        }

        AppearanceGene.Set(selected, field, encoded.Select(c => c.ToString()).ToArray());
        return true;
    }

    private void BeginAppearance(EntityUid uid, DnaModifierConsoleComponent component, EntityUid subject,
        EntityUid user, UniqueIdentifiersData selected, string? field, string[]? fields = null)
    {
        var answer = GeneticSequence.Generate(_random, GeneticSequence.AppearancePairs);
        _pendingSequences[uid] = new PendingSequence
        {
            Subject = subject, User = user, Appearance = selected.Clone(), Field = field, Fields = fields, Answer = answer,
            State = new GeneticPuzzleState
            {
                Token = ++_sequenceToken, Title = field == null ? Loc.GetString("dna-eu-all") : Loc.GetString("dna-eu-" + field),
                Original = GeneticSequence.HideAppearance(_random, answer), Appearance = true
            }
        };
        UpdateUserInterface(uid, component);
    }

    private void OnSelectBufferAppearance(EntityUid uid, DnaModifierConsoleComponent component, GeneticBufferAppearanceMessage args)
    {
        if (!TrySubject(uid, component, out var subject) ||
            !_dnaClient.TryGetBufferData(uid, args.Buffer, out var sample) || sample.Identifier is not { } appearance ||
            (!AppearanceGene.Exists(args.Field) && args.Field.Length != 0))
            return;
        BeginAppearance(uid, component, subject, args.Actor, appearance, args.Field.Length == 0 ? null : args.Field);
    }

    private void OnCombineGenes(EntityUid uid, DnaModifierConsoleComponent component, GeneticCombineMessage args)
    {
        // One reaction at a time per console.
        if (_pendingCombines.ContainsKey(uid))
            return;
        if (!TrySubject(uid, component, out var subject) ||
            FindGene(subject, args.First) is not { } first || FindGene(subject, args.Second) is not { } second ||
            first == second || !IsDiscovered(first.EnzymesPrototypeId) || !IsDiscovered(second.EnzymesPrototypeId))
            return;

        var ingredients = new HashSet<string> { first.EnzymesPrototypeId, second.EnzymesPrototypeId };
        var recipe = _prototypeManager.EnumeratePrototypes<GeneticRecipePrototype>()
            .FirstOrDefault(r => r.Required.SetEquals(ingredients));
        var result = subject.Comp.EnzymesPrototypes?.FirstOrDefault(g => g.EnzymesPrototypeId == recipe?.Result);

        // The outcome is applied only when the timer expires, but the recipe
        // (or the lack of one) is already known. A pair without a recipe still
        // runs the full reaction and fails at the end, so the player always
        // sees the progress bar and hears the failure sound.
        var now = _timing.CurTime;
        _combineStatus[uid] = string.Empty;
        _pendingCombines[uid] = new PendingCombine
        {
            Subject = subject.Owner,
            User = args.Actor,
            Result = result?.EnzymesPrototypeId,
            Start = now,
            End = now + component.CombineDuration,
            NextUpdate = now,
        };
        UpdateUserInterface(uid, component);
    }

    /// <summary>
    /// Advances the 10 second combination reactions and resolves the ones whose
    /// timer expired. Called every tick from the console system's Update.
    /// </summary>
    private void UpdateCombines()
    {
        if (_pendingCombines.Count == 0)
            return;

        var now = _timing.CurTime;
        // Resolving removes entries, so iterate over a snapshot.
        foreach (var (console, pending) in _pendingCombines.ToArray())
        {
            if (!TryComp<DnaModifierConsoleComponent>(console, out var component))
            {
                _pendingCombines.Remove(console);
                continue;
            }

            if (now >= pending.End)
            {
                ResolveCombine(console, component, pending);
                continue;
            }

            // About ten updates per second keeps the bar smooth instead of
            // jumping once per periodic console refresh.
            if (now < pending.NextUpdate)
                continue;
            pending.NextUpdate = now + TimeSpan.FromSeconds(0.1);
            UpdateUserInterface(console, component);
        }
    }

    private void ResolveCombine(EntityUid uid, DnaModifierConsoleComponent component, PendingCombine pending)
    {
        _pendingCombines.Remove(uid);

        // The scanned body may have been ejected or replaced during the
        // reaction; never apply the result to a different subject.
        if (!TrySubject(uid, component, out var subject) || subject.Owner != pending.Subject)
        {
            FailCombine(uid, component);
            return;
        }

        var result = FindGeneById(subject, pending.Result);
        if (result == null || _dnaModifier.IsGeneActive(subject, result))
        {
            FailCombine(uid, component);
            return;
        }

        // Recipe results cannot be sequenced directly. Combining the ingredients
        // is the only way to reveal and activate the crafted gene.
        var newlyDiscovered = _dnaModifier.DiscoverGene(result.EnzymesPrototypeId, allowRecipe: true);

        // A crafted gene is still a scientific discovery. Reward it through
        // the same research path used by ordinary sequencing, but only once.
        if (newlyDiscovered && TryComp<ResearchClientComponent>(uid, out var client) && client.Server is { } server)
        {
            var points = Difficulty(result.EnzymesPrototypeId) * 500;
            _research.ModifyServerPoints(server, points);
            _popup.PopupEntity(Loc.GetString("dna-sequence-research-reward", ("points", points)), uid, pending.User);
            _radio.SendRadioMessage(uid,
                Loc.GetString("dna-sequence-research-radio", ("gene", GeneName(result.EnzymesPrototypeId)), ("points", points)),
                "Science", uid, escapeMarkup: false);
        }

        _dnaModifier.SetGeneActive(subject, result, true);

        // Recipe genes cannot be sequenced, so instead of a "sequence to
        // identify" message the combine tab reports which block received
        // the activated gene.
        _combineStatus[uid] = Loc.GetString("dna-combine-success", ("number", result.Order));
        _audio.PlayPvs(component.CombineSuccessSound, uid);
        UpdateUserInterface(uid, component);
    }

    private void FailCombine(EntityUid uid, DnaModifierConsoleComponent component)
    {
        _combineStatus[uid] = Loc.GetString("dna-combine-failed");
        _audio.PlayPvs(component.CombineFailureSound, uid);
        UpdateUserInterface(uid, component);
    }

    /// <summary>
    /// Applies the biological cost of a failed sequence or a gene activation.
    /// The reaction ignores protection, blocking and dodging so the console
    /// always hurts the scanned subject.
    /// </summary>
    private void ApplySequenceDamage(EntityUid subject, float poison, float genetic)
    {
        // Activating the Species gene can replace the scanned body. Never
        // damage an entity that no longer exists.
        if (!Exists(subject))
            return;

        var damage = new DamageSpecifier();
        if (poison > 0)
            damage.DamageDict["Poison"] = poison;
        if (genetic > 0)
            damage.DamageDict["Genetic"] = genetic;
        if (damage.Empty)
            return;

        _damage.TryChangeDamage(subject, damage,
            ignoreResistances: true, canBeCancelled: false, ignoreBlockers: true, canMiss: false);
    }

    private static EnzymesPrototypeInfo? FindGeneById(Entity<DnaModifierComponent> subject, string? id)
        => id == null
            ? null
            : subject.Comp.EnzymesPrototypes?.FirstOrDefault(g => g.EnzymesPrototypeId == id);
}


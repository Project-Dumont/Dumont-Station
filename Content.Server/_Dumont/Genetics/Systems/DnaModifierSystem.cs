using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Content.Server.Administration.Logs;
using Content.Server.Chat.Systems;
using Content.Server.Inventory;
using Content.Server.Prayer;
using Content.Server.Traits.Assorted;
using Content.Goobstation.Shared.Traits.Components;
using Content.Shared.Buckle;
using Content.Shared.Buckle.Components;
using Content.Shared.Chat.Prototypes;
using Content.Shared.Cloning.Events;
using Content.Shared.Body.Part;
using Content.Shared._Shitmed.Body.Part;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Database;
using Content.Shared.Forensics.Components;
using Content.Shared.Flash;
using Content.Shared.Genetics;
using Content.Shared.Genetics.Systems;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.IdentityManagement;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.Traits;
using Robust.Shared.Enums;
using Robust.Shared.GameObjects.Components.Localization;
using Robust.Shared.Log;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Containers;
using Robust.Shared.Timing;

namespace Content.Server.Genetics.System;

public sealed partial class DnaModifierSystem : SharedDnaModifierSystem
{
    // Species changes replace the entity and synchronously rebuild its DNA.
    // Keep a per-entity guard so nested/deferred DNA updates cannot start a
    // second replacement before the first one has finished.
    private readonly HashSet<EntityUid> _speciesTransitions = new();

    [Dependency] private readonly IAdminLogManager _admin = default!;
    [Dependency] private readonly SharedBuckleSystem _buckle = default!;
    [Dependency] private readonly ChatSystem _chat = default!;
    [Dependency] private readonly DamageableSystem _damage = default!;
    [Dependency] private readonly IEntityManager _entManager = default!;
    [Dependency] private readonly EnsureMarkingSystem _ensureMarking = default!;
    [Dependency] private readonly StructuralEnzymesIndexerSystem _enzymesIndexer = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly SharedHumanoidAppearanceSystem _humanoidAppearance = default!;
    [Dependency] private readonly GrammarSystem _grammar = default!;
    [Dependency] private readonly SharedIdentitySystem _identity = default!;
    [Dependency] private readonly ServerInventorySystem _inventory = default!;
    [Dependency] private readonly MarkingPrototypesIndexerSystem _markingIndexer = default!;

    // Categories that can stack several markings in the character editor
    // plus their appearance-field groups. Slot 1 uses the classic fields;
    // slots 2-6 append the slot number to the field name.
    private static readonly (MarkingCategories Category, string ColorGroup, string StyleName)[] MarkingLayerGroups =
    {
        (MarkingCategories.HeadTop, "HeadAccessoryColor", "HeadAccessoryStyle"),
        (MarkingCategories.Head, "HeadMarkingColor", "HeadMarkingStyle"),
        (MarkingCategories.Chest, "BodyMarkingColor", "BodyMarkingStyle"),
        (MarkingCategories.Tail, "TailMarkingColor", "TailMarkingStyle"),
        (MarkingCategories.Snout, "SnoutColor", "SnoutStyle"),
    };

    private const int MaxMarkingLayers = AppearanceGene.MaxMarkingLayers;
    [Dependency] private readonly MetaDataSystem _metaData = default!;
    [Dependency] private readonly SharedMindSystem _mindSystem = default!;
    [Dependency] private readonly MobThresholdSystem _mobThreshold = default!;
    [Dependency] private readonly MovementSpeedModifierSystem _movementSpeed = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly PrayerSystem _prayerSystem = default!;
    [Dependency] private readonly IPrototypeManager _prototype = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly SharedContainerSystem _container = default!;

    private static readonly ProtoId<EmotePrototype> Scream = "Scream";

    // Beneficial genes that the "Genoma Defeituoso" trait can grant as a
    // dormant gene. Keep this list in sync with the console's gene list.
    private static readonly string[] DormantBeneficialGenes =
    {
        "MutationPressureAdaptation",
        "MutationInsulated",
        "GeneticsNeotenyIntermediate",
        "GeneticsNoBreathingBasic",
        "GeneticsRegenerationIntermediate",
        "GeneticsNightVisionIntermediate",
        "MutationHeatAdaptation",
        "MutationColdAdaptation",
        "MutationStimmed",
        "GeneticsStrongMinor",
        "MutationStrength",
        "GeneticsFlashImmunityIntermediate",
        "MutationDogNose",
        "GeneticsPsyResistBasic",
        "GeneticsSpeedUpIntermediate",
        "GeneticsSoberMinor",
        "MutationWebbingProduction",
        "GeneticsLongVisionBasic",
        "GeneticsMatterEaterBasic",
    };

    public override void Initialize()
    {
        base.Initialize();

        InitializeInjector();
        InitializeGeneTraits();
        InitializeMap();

        SubscribeLocalEvent<DnaModifierComponent, ComponentInit>(OnDnaModifierInit);
        SubscribeLocalEvent<DnaModifierComponent, ComponentStartup>(OnDnaModifierStartup);
        SubscribeLocalEvent<DnaModifierDeviationComponent, ComponentStartup>(OnDnaDeviation);

        SubscribeLocalEvent<DnaModifierComponent, CureDnaDiseaseAttemptEvent>(OnTryCureDnaDisease);
        SubscribeLocalEvent<DnaModifierComponent, MutateDnaAttemptEvent>(OnTryMutateDna);

        SubscribeLocalEvent<DnaModifierComponent, DamageChangedEvent>(OnDamageChanged);
        SubscribeLocalEvent<DnaModifierComponent, FlashAttemptEvent>(OnFlashAttempt);
        SubscribeLocalEvent<DnaModifierComponent, CloningEvent>(OnCloning);
    }

    private void OnCloning(Entity<DnaModifierComponent> original, ref CloningEvent args)
    {
        // The DNA string is the unique-enzyme identifier shown by the genetics
        // console. Cloning creates a new entity, so explicitly copy it after
        // the clone components are initialized instead of allowing a new DNA
        // value to be generated for the clone.
        if (!TryComp<DnaComponent>(original, out var originalDna))
            return;

        var cloneDna = EnsureComp<DnaComponent>(args.CloneUid);
        cloneDna.DNA = originalDna.DNA;
        Dirty(args.CloneUid, cloneDna);
    }

    private void OnFlashAttempt(Entity<DnaModifierComponent> ent, ref FlashAttemptEvent args)
    {
        // Keep the genetics immunity effective even when another system replaces
        // or removes the component added by the gene prototype.
        if (ent.Comp.AppliedGenes.Contains("GeneticsFlashImmunityIntermediate"))
            args.Cancelled = true;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        UpdateDormantGenes(frameTime);

        var instabilityQuery = EntityQueryEnumerator<DnaInstabilityComponent>();
        while (instabilityQuery.MoveNext(out var uid, out var instabilityComponent))
        {
            // Instability is only meaningful while at least one non-species gene
            // is actually applied. Remove stale components left by DNA changes,
            // cloning, or deserialization before producing any symptoms.
            if (!TryComp<DnaModifierComponent>(uid, out var dnaModifier) || dnaModifier.AppliedGenes.Count == 0)
            {
                RemComp<DnaInstabilityComponent>(uid);
                continue;
            }

            var calculatedInstability = 0;
            foreach (var geneId in dnaModifier.AppliedGenes)
            {
                // Dormant genes are free even after they wake up; they are
                // meant to be a bonus, not an instability source.
                if (dnaModifier.EnzymesPrototypes?.Any(g => g.EnzymesPrototypeId == geneId && g.Dormant) == true)
                    continue;

                if (_prototype.TryIndex<StructuralEnzymesPrototype>(geneId, out var gene))
                    calculatedInstability += gene.CostInstability;
            }

            // Reconcile the component every tick. A stale DnaInstabilityComponent
            // can survive a DNA reset/deserialization even when the stored total
            // instability already equals the recalculated value. In that case the
            // old stage would still apply damage and popups to an otherwise stable
            // entity.
            if (calculatedInstability != dnaModifier.Instability)
                UpdateInstability(uid, dnaModifier, calculatedInstability);

            var stage = GeneticsInstabilityRules.Stage(calculatedInstability);
            if (stage == 0)
            {
                RemComp<DnaInstabilityComponent>(uid);
                continue;
            }

            instabilityComponent.Stage = stage;

            if (instabilityComponent.NextTimeTick <= 0)
            {
                instabilityComponent.NextTimeTick = 10;
                if (!TryComp<MobThresholdsComponent>(uid, out var uidThresholds)
                    || uidThresholds.CurrentThresholdState is MobState.Dead)
                    continue;

                switch (instabilityComponent.Stage)
                {
                    case 1: InstabilityStageOne(uid); break;
                    case 2: InstabilityStageTwo(uid); break;
                    case 3: InstabilityStageThree(uid); break;
                    default: break;
                }
            }
            instabilityComponent.NextTimeTick -= frameTime;
        }
    }

    private void OnDnaModifierInit(EntityUid uid, DnaModifierComponent component, ComponentInit args)
    {
        InitializeStructuralEnzymes(uid, component);

        _ = InitializeDelayAsync(uid, component);
    }

    private void OnDnaModifierStartup(EntityUid uid, DnaModifierComponent component, ComponentStartup args)
    {
        // ComponentInit may run before HumanoidAppearance is available on some
        // spawn paths (clones, job variants, admin-spawned prototypes). By
        // startup every component is present, so reconcile the synthetic
        // species gene with the form the entity was actually spawned as.
        // This only fixes the flag; it never replaces the entity at spawn.
        if (component.EnzymesPrototypes == null)
            return;

        var species = component.EnzymesPrototypes
            .FirstOrDefault(g => g.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene);
        if (species == null)
            return;

        var shouldBeActive = IsSpeciesUpperForm(uid, component);
        if (species.Active == shouldBeActive)
            return;

        species.Active = shouldBeActive;
        Dirty(uid, component);
    }

    private void OnDnaDeviation(EntityUid uid, DnaModifierDeviationComponent component, ComponentStartup args)
    {
        if (!TryComp<DnaModifierComponent>(uid, out var dnaModifier) || dnaModifier.EnzymesPrototypes == null)
            return;

        // A dormant gene is already assigned; do not reroll if the component is
        // started again (e.g. after cloning or component re-addition).
        if (dnaModifier.EnzymesPrototypes.Any(enzyme => enzyme.Dormant))
            return;

        var beneficialEnzymes = DormantBeneficialGenes
            .Select(id => dnaModifier.EnzymesPrototypes.FirstOrDefault(enzyme => enzyme.EnzymesPrototypeId == id))
            .Where(enzyme => enzyme is { Active: false, Dormant: false } && !IsRecipeResult(enzyme.EnzymesPrototypeId))
            .Cast<EnzymesPrototypeInfo>()
            .ToList();

        var diseaseEnzymes = dnaModifier.EnzymesPrototypes
            .Where(enzyme =>
            {
                if (enzyme.Active || enzyme.Dormant || IsRecipeResult(enzyme.EnzymesPrototypeId) ||
                    !_prototype.TryIndex<StructuralEnzymesPrototype>(enzyme.EnzymesPrototypeId, out var enzymePrototype))
                    return false;

                return enzymePrototype.Category == GeneticCategoryPrototype.Disease;
            })
            .ToList();

        if (beneficialEnzymes.Count == 0 && diseaseEnzymes.Count == 0)
            return;

        // Half of the rolls grant a dormant beneficial gene, the other half
        // grant one of the console diseases.
        var grantBeneficial = beneficialEnzymes.Count > 0 &&
            (diseaseEnzymes.Count == 0 || _random.Prob(0.5f));

        if (grantBeneficial)
        {
            var enzyme = _random.Pick(beneficialEnzymes);
            enzyme.Active = false;
            enzyme.Dormant = true;
            enzyme.DormantTrigger = (DormantGeneTrigger)_random.Next(
                (int)DormantGeneTrigger.Vacuum,
                (int)DormantGeneTrigger.Heat + 1);
        }
        else
        {
            var enzyme = _random.Pick(diseaseEnzymes);
            enzyme.Active = true;
        }

        TryChangeStructuralEnzymes((uid, dnaModifier));

        Dirty(uid, dnaModifier);
    }

    private async Task InitializeDelayAsync(EntityUid uid, DnaModifierComponent component)
    {
        await Task.Delay(1);
        InitializeUniqueIdentifiers(uid, component);

        await Task.Delay(1);
        CheckDeviations(uid, component);

        Dirty(uid, component);
    }

    #region Deep Cloning
    public UniqueIdentifiersData? CloneUniqueIdentifiers(UniqueIdentifiersData? source)
    {
        if (source == null)
            return null;

        return source.Clone();
    }

    public List<EnzymesPrototypeInfo>? CloneEnzymesPrototypes(List<EnzymesPrototypeInfo>? source)
    {
        if (source == null)
            return null;

        return source.Select(e => (EnzymesPrototypeInfo)e.Clone()).ToList();
    }
    #endregion

    /// <summary>
    ///     Rebuilds the stored unique identifiers from the entity's live humanoid
    ///     appearance. The initial capture runs asynchronously during component
    ///     init and is never refreshed afterwards, so the stored copy can drift
    ///     from the real body. Call this before any code reads or copies the
    ///     stored identifiers out as a genetic sample.
    /// </summary>
    public void RefreshUniqueIdentifiers(Entity<DnaModifierComponent> ent)
    {
        if (!HasComp<HumanoidAppearanceComponent>(ent))
            return;

        InitializeUniqueIdentifiers(ent, ent.Comp);
        Dirty(ent, ent.Comp);
    }

    #region Initialize U.I.
    private void InitializeUniqueIdentifiers(EntityUid uid, DnaModifierComponent component)
    {
        if (!TryComp<HumanoidAppearanceComponent>(uid, out var humanoid))
        {
            InitializeSyntheticIdentifiers(uid, component);
            return;
        }

        var unique = new UniqueIdentifiersData
        {
            ID = $"UniqueIdentifiers{uid}",
            Height = ScaleToGenes(humanoid.Height),
            Width = ScaleToGenes(humanoid.Width),
        };
        var previous = component.UniqueIdentifiers;
        var markings = humanoid.MarkingSet;
        var empty = new[] { "0", "0", "0" };
        // One lookup instead of scanning the whole marking list per layer.
        var prototypeHex = _markingIndexer.GetAllMarkingPrototypes()
            .GroupBy(info => info.MarkingPrototypeId)
            .ToDictionary(group => group.Key, group => group.First().HexValue);

        void SetColor(string group, Color color)
        {
            var hex = ConvertColorToHexArray(color);
            AppearanceGene.Set(unique, group + "R", new[] { hex[0], hex[1], hex[2] });
            AppearanceGene.Set(unique, group + "G", new[] { hex[3], hex[4], hex[5] });
            AppearanceGene.Set(unique, group + "B", new[] { hex[6], hex[7], hex[8] });
        }

        // Missing markings keep the previous colour so rescanning the same
        // body never reshuffles the EU tab.
        void RandomColor(string group)
        {
            foreach (var channel in "RGB")
                AppearanceGene.Set(unique, group + channel,
                    Stable(previous is null ? null : AppearanceGene.Get(previous, group + channel),
                        GenerateRandomHexValues));
        }

        void SetStyle(string field, string? markingId)
        {
            var value = empty;
            if (markingId is { } id && prototypeHex.TryGetValue(id, out var hex))
                value = hex;
            AppearanceGene.Set(unique, field, value);
        }

        void CaptureCategory(MarkingCategories category, string group, string styleField)
        {
            if (!markings.TryGetCategory(category, out var list))
            {
                RandomColor(group);
                AppearanceGene.Set(unique, styleField, empty);
                return;
            }

            SetColor(group, GetFirstMarkingColor(list));
            SetStyle(styleField, list.FirstOrDefault()?.MarkingId);
        }

        // Hair keeps the main colour of the top layer plus the colour of the
        // second sprite layer, which the editor exposes as "secondary hair".
        if (markings.TryGetCategory(MarkingCategories.Hair, out var hair))
        {
            SetColor("HairColor", GetFirstMarkingColor(hair));
            SetStyle(nameof(UniqueIdentifiersData.HairStyle), hair.FirstOrDefault()?.MarkingId);
            if (hair.Count > 1)
                SetColor("SecondaryHairColor",
                    hair[1].MarkingColors.Count > 0 ? hair[1].MarkingColors[0] : Color.White);
            else
                RandomColor("SecondaryHairColor");
        }
        else
        {
            RandomColor("HairColor");
            RandomColor("SecondaryHairColor");
            AppearanceGene.Set(unique, nameof(UniqueIdentifiersData.HairStyle), empty);
        }

        CaptureCategory(MarkingCategories.FacialHair, "BeardColor", nameof(UniqueIdentifiersData.BeardStyle));

        var coloration = _prototype.Index<SpeciesPrototype>(humanoid.Species).SkinColoration;
        unique.SkinTone = coloration == HumanoidSkinColor.HumanToned
            ? ConvertSkinToneToHexArray(humanoid.SkinColor)
            : Stable(previous?.SkinTone, GenerateRandomToneValues);

        if (coloration is HumanoidSkinColor.Hues or HumanoidSkinColor.TintedHues
            or HumanoidSkinColor.VoxFeathers or HumanoidSkinColor.AnimalFur)
        {
            SetColor("FurColor", humanoid.SkinColor);
        }
        else
        {
            foreach (var channel in "RGB")
                AppearanceGene.Set(unique, "FurColor" + channel, new[] { "F", "F", "F" });
        }

        // Slot 1 shares the classic fields; slots 2-6 append the slot number.
        // An absent layer stays empty (and disappears from the EU tab) instead
        // of receiving a random colour.
        foreach (var (category, colorGroup, styleName) in MarkingLayerGroups)
        {
            CaptureCategory(category, colorGroup, styleName);
            markings.TryGetCategory(category, out var layers);
            for (var slot = 2; slot <= MaxMarkingLayers; slot++)
            {
                var group = colorGroup + slot;
                var styleField = styleName + slot;
                if (layers is { } list && list.Count >= slot)
                {
                    var marking = list[slot - 1];
                    SetColor(group, marking.MarkingColors.Count > 0 ? marking.MarkingColors[0] : Color.White);
                    SetStyle(styleField, marking.MarkingId);
                }
                else
                {
                    foreach (var channel in "RGB")
                        AppearanceGene.Set(unique, group + channel, Array.Empty<string>());
                    AppearanceGene.Set(unique, styleField, Array.Empty<string>());
                }
            }
        }

        SetColor("EyeColor", humanoid.EyeColor);

        // The blocks encode the sex, but the values inside the range are
        // random. Keep the previous value while the sex is unchanged so
        // repeated scans do not reshuffle the EU.
        if (previous?.Gender is { Length: 3 } && DecodeGenderSex(previous.Gender) == humanoid.Sex)
            unique.Gender = (string[]) previous.Gender.Clone();
        else
            unique.Gender = humanoid.Sex switch
            {
                // Stay inside the decoder range; the old male range overlapped
                // female and turned many male samples female on injection.
                Sex.Female => GenerateTripleHexValues(0x0, 0x6, 0x0, 0x8, 0x0, 0x4),
                Sex.Male => GenerateTripleHexValues(0x6, 0x8, 0x0, 0x8, 0x0, 0x9),
                _ => GenerateTripleHexValues(0x8, 0x10, 0x7, 0x10, 0x9, 0x10),
            };

        component.UniqueIdentifiers = unique;
    }

    private void InitializeSyntheticIdentifiers(EntityUid uid, DnaModifierComponent component)
    {
        // Non-humanoid DNA is fully synthetic; regenerating it on every scan
        // churned the values for no reason. Keep the existing data.
        if (component.UniqueIdentifiers is { } before)
        {
            component.UniqueIdentifiers = before;
            return;
        }

        var unique = new UniqueIdentifiersData { ID = $"StructuralEnzymes{uid}" };
        var empty = new[] { "0", "0", "0" };
        foreach (var group in new[]
                 {
                     "HairColor", "SecondaryHairColor", "BeardColor", "FurColor", "HeadAccessoryColor",
                     "HeadMarkingColor", "BodyMarkingColor", "TailMarkingColor", "EyeColor"
                 })
        {
            foreach (var channel in "RGB")
                AppearanceGene.Set(unique, group + channel, GenerateRandomHexValues());
        }

        unique.SkinTone = GenerateRandomToneValues();
        unique.Gender = _random.Next(0, 2) == 0
            ? GenerateTripleHexValues(0x0, 0x6, 0x0, 0x8, 0x0, 0x4)
            : GenerateTripleHexValues(0x6, 0x8, 0x0, 0x8, 0x0, 0x9);
        foreach (var field in new[] { nameof(UniqueIdentifiersData.HairStyle), nameof(UniqueIdentifiersData.BeardStyle) })
            AppearanceGene.Set(unique, field, GenerateRandomHexValues());
        foreach (var field in new[]
                 {
                     nameof(UniqueIdentifiersData.HeadAccessoryStyle), nameof(UniqueIdentifiersData.HeadMarkingStyle),
                     nameof(UniqueIdentifiersData.BodyMarkingStyle), nameof(UniqueIdentifiersData.TailMarkingStyle)
                 })
            AppearanceGene.Set(unique, field, empty);

        component.UniqueIdentifiers = unique;
    }

    // Fields with no visual source on the body (missing markings, synthetic
    // DNA) use the previously stored value on re-scan so the EU tab never
    // changes for the same entity between two scans.
    private static string[] Stable(string[]? previous, Func<string[]> generate)
    {
        if (previous is { Length: 3 })
            return (string[])previous.Clone();

        return generate();
    }

    private static Sex? DecodeGenderSex(string[]? gender)
    {
        if (gender == null || gender.Length < 3)
            return null;

        int v0, v1, v2;
        try
        {
            v0 = Convert.ToInt32(gender[0], 16);
            v1 = Convert.ToInt32(gender[1], 16);
            v2 = Convert.ToInt32(gender[2], 16);
        }
        catch (Exception)
        {
            return null;
        }

        return (v0, v1, v2) switch
        {
            ( <= 0x5, <= 0x7, <= 0x3) => Sex.Female,
            ( < 0x8, <= 0x7, < 0x9) => Sex.Male,
            ( >= 0x8, >= 0x7, >= 0x9) => Sex.Unsexed,
            _ => null
        };
    }
    #endregion

    #region Initialize S.E.
    private void InitializeStructuralEnzymes(EntityUid uid, DnaModifierComponent component)
    {
        var enzymesPrototypes = _enzymesIndexer.GetAllEnzymesPrototypes();
        var uniqueEnzymesPrototypes = new List<EnzymesPrototypeInfo>();
        var hasHumanoidAppearance = IsSpeciesUpperForm(uid, component);

        foreach (var enzymePrototype in enzymesPrototypes)
        {
            var uniqueEnzyme = new EnzymesPrototypeInfo
            {
                EnzymesPrototypeId = enzymePrototype.EnzymesPrototypeId,
                Order = enzymePrototype.Order,
                Active = component.IntrinsicGenes.Contains(enzymePrototype.EnzymesPrototypeId) ||
                    (enzymePrototype.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene && hasHumanoidAppearance)
            };

            uniqueEnzymesPrototypes.Add(uniqueEnzyme);
        }

        component.EnzymesPrototypes = uniqueEnzymesPrototypes;

        // Apply prototype-defined genes immediately. They are already present
        // on the animal in most cases, but this also covers passive traits and
        // gene actions that have no standalone entity component.
        foreach (var id in component.IntrinsicGenes)
        {
            if (!_prototype.TryIndex<StructuralEnzymesPrototype>(id, out var prototype))
                continue;

            var owned = new HashSet<Type>();
            if (prototype.AddComponent != null)
            {
                foreach (var entry in prototype.AddComponent)
                {
                    if (!_entManager.HasComponent(uid, entry.Value.Component.GetType()))
                        owned.Add(entry.Value.Component.GetType());
                }

                EntityManager.AddComponents(uid, prototype.AddComponent, false);
            }

            component.GeneComponents[id] = owned;
            component.AppliedGenes.Add(id);
            ApplyGeneTraits((uid, component), prototype, true);
        }
    }

    /// <summary>
    /// Returns whether the entity currently is the playable (upper) form of its
    /// configured species pair. The species prototype is preferred over the
    /// entity prototype id so job/antagonist variants (e.g.
    /// MobHumanSyndicateAgent) still count as humanoids instead of animals.
    /// </summary>
    private bool IsSpeciesUpperForm(EntityUid uid, DnaModifierComponent component)
    {
        var hasHumanoid = HasComp<HumanoidAppearanceComponent>(uid);

        if (component.Upper is not { } upper)
        {
            if (component.Lowest is { } lowest &&
                TryComp<MetaDataComponent>(uid, out var lowestMeta) &&
                lowestMeta.EntityPrototype?.ID == lowest.Id)
                return false;

            return hasHumanoid;
        }

        if (TryComp<HumanoidAppearanceComponent>(uid, out var humanoid) &&
            _prototype.TryIndex<SpeciesPrototype>(humanoid.Species, out var species) &&
            species.Prototype == upper)
            return true;

        if (TryComp<MetaDataComponent>(uid, out var meta) &&
            meta.EntityPrototype?.ID == upper.Id)
            return true;

        return false;
    }

    #endregion

    #region Instability
    private void UpdateInstability(EntityUid uid, DnaModifierComponent component, int totalInstability)
    {
        component.Instability = totalInstability;
        if (GeneticsInstabilityRules.Stage(totalInstability) == 0)
        {
            if (HasComp<DnaInstabilityComponent>(uid))
                RemComp<DnaInstabilityComponent>(uid);
            return;
        }

        var instabilityComp = EnsureComp<DnaInstabilityComponent>(uid);
        instabilityComp.Stage = GeneticsInstabilityRules.Stage(totalInstability);

        Dirty(uid, component);
    }

    private void CheckDeviations(EntityUid uid, DnaModifierComponent component)
    {
        if (component.EnzymesPrototypes == null)
            return;

        // AppliedGenes is runtime state and includes active intrinsic genes.
        component.AppliedGenes.RemoveWhere(id => !component.GeneComponents.ContainsKey(id));

        // A gene is active only when it was explicitly applied to the DNA.
        // Inferring genes from ordinary components made every mob appear to
        // have all of the genes whose effects it happened to share.
        var costs = new List<int>();
        foreach (var geneId in component.AppliedGenes)
        {
            if (!_prototype.TryIndex<StructuralEnzymesPrototype>(geneId, out var enzymePrototype))
                continue;

            costs.Add(enzymePrototype.CostInstability);
        }

        UpdateInstability(uid, component, GeneticsInstabilityRules.Sum(costs));
    }

    private void InstabilityStageOne(EntityUid uid)
    {
        if (_random.NextFloat() < 0.05f)
        {
            var damage = new DamageSpecifier { DamageDict = { { "Heat", 2.5 } } };
            _damage.TryChangeDamage(uid, damage, true);

            _popup.PopupEntity(Loc.GetString("dna-instability-stage-one"), uid, uid, PopupType.SmallCaution);
        }
    }

    private void InstabilityStageTwo(EntityUid uid)
    {
        if (_random.NextFloat() < 0.25f)
        {
            var damage = new DamageSpecifier { DamageDict = { { "Heat", 2.5 }, { "Blunt", 10 }, { "Structural", 2 } } };

            _damage.TryChangeDamage(uid, damage, true);

            _chat.TryEmoteWithoutChat(uid, _prototype.Index(Scream), true);
            _popup.PopupEntity(Loc.GetString("dna-instability-stage-two"), uid, uid, PopupType.SmallCaution);
        }
    }

    private void InstabilityStageThree(EntityUid uid)
    {
        if (_random.NextFloat() < 0.5f)
        {
            var damage = new DamageSpecifier { DamageDict = { { "Heat", 5 }, { "Blunt", 50 }, { "Structural", 4 } } };

            _damage.TryChangeDamage(uid, damage, true);

            _chat.TryEmoteWithoutChat(uid, _prototype.Index(Scream), true);
            _popup.PopupEntity(Loc.GetString("dna-instability-stage-three"), uid, uid, PopupType.LargeCaution);
        }
    }
    #endregion

    public void ChangeDna(Entity<DnaModifierComponent> ent, EnzymeInfo enzyme)
    {
        if (enzyme.Identifier != null) ent.Comp.UniqueIdentifiers = enzyme.Identifier.Clone();
        var transferSpecies = false;
        if (enzyme.Info != null && ent.Comp.EnzymesPrototypes != null)
        {
            foreach (var gene in enzyme.Info)
            {
                if (gene.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene)
                    transferSpecies = true;

                var current = ent.Comp.EnzymesPrototypes.FirstOrDefault(e => e.EnzymesPrototypeId == gene.EnzymesPrototypeId);
                if (current != null)
                    current.Active = gene.Active;
            }
        }

        Dirty(ent, ent.Comp);

        TryChangeUniqueIdentifiers(ent);

        // A sample that carries the Species block is an explicit species
        // transfer. Force the form swap here instead of relying on the generic
        // refresh, which only restores animals created by this gene.
        if (transferSpecies && ent.Comp.EnzymesPrototypes != null)
        {
            var species = ent.Comp.EnzymesPrototypes
                .FirstOrDefault(g => g.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene);
            if (species != null)
            {
                TryChangeLastBlock(ent.Owner, ent.Comp, species);
                if (TerminatingOrDeleted(ent.Owner))
                    return;
            }
        }

        TryChangeStructuralEnzymes(ent);
    }

    public void ChangeDna(Entity<DnaModifierComponent> ent, int type)
    {
        switch (type)
        {
            case 0: TryChangeUniqueIdentifiers(ent); break;
            case 1: TryChangeStructuralEnzymes(ent); break;
        }
    }

    public void ChangeDna(Entity<DnaModifierComponent?> uid, bool showMessages = true)
    {
        if (!Resolve(uid, ref uid.Comp))
            return;

        TryChangeUniqueIdentifiers((uid, uid.Comp));
        TryChangeStructuralEnzymes((uid, uid.Comp), showMessages);
    }

    #region Modify U.I.

    private void TryChangeUniqueIdentifiers(Entity<DnaModifierComponent> ent, HumanoidAppearanceComponent? humanoid = null)
    {
        if (ent.Comp.UniqueIdentifiers?.EntityName is { } entityName)
            // Genetics changes the entity's displayed name only. Suppress the
            // rename event here so the shared ID card/PDA systems do not copy
            // the genetic name onto the character's identification card.
            _metaData.SetEntityName(ent, entityName, raiseEvents: false);
        if (!Resolve(ent, ref humanoid, false) || ent.Comp.UniqueIdentifiers == null)
            return;

        var uniqueIdentifiers = ent.Comp.UniqueIdentifiers;
        UpdateSkin((ent, humanoid), uniqueIdentifiers);
        UpdateMarkings((ent, humanoid), uniqueIdentifiers);
        UpdateEyeColor((ent, humanoid), uniqueIdentifiers);
        UpdateGender((ent, humanoid), uniqueIdentifiers);
        UpdateScale((ent, humanoid), uniqueIdentifiers);

        Dirty(ent, humanoid);
    }

    private void UpdateSkin(Entity<HumanoidAppearanceComponent> humanoid, UniqueIdentifiersData uniqueIdentifiers)
    {
        var speciesProto = _prototype.Index<SpeciesPrototype>(humanoid.Comp.Species);
        var oldSkinColor = humanoid.Comp.SkinColor;

        switch (speciesProto.SkinColoration)
        {
            case HumanoidSkinColor.HumanToned:
                humanoid.Comp.SkinColor = ConvertSkinToneToColor(uniqueIdentifiers.SkinTone);
                break;

            case HumanoidSkinColor.Hues:
            case HumanoidSkinColor.TintedHues:
            case HumanoidSkinColor.VoxFeathers:
            case HumanoidSkinColor.AnimalFur:
                var newColor = HexToColor(
                    uniqueIdentifiers.FurColorR, uniqueIdentifiers.FurColorG, uniqueIdentifiers.FurColorB);

                if (speciesProto.SkinColoration == HumanoidSkinColor.AnimalFur)
                    newColor = SkinColor.ClosestAnimalFurColor(newColor);

                humanoid.Comp.SkinColor = newColor;
                break;
        }

        // The body parts (Shitmed) and the custom base layers bake a snapshot
        // of the skin color; rendering ignores SkinColor for those layers, so
        // without this the sprite keeps the old color while the EU reports
        // the new one.
        ApplySkinColorToBody(humanoid, oldSkinColor, humanoid.Comp.SkinColor);
    }

    private void ApplySkinColorToBody(Entity<HumanoidAppearanceComponent> humanoid, Color oldSkinColor, Color newSkinColor)
    {
        if (oldSkinColor == newSkinColor)
            return;

        var updated = false;

        foreach (var (layer, info) in humanoid.Comp.CustomBaseLayers)
        {
            // Null color means "follow SkinColor" and is already covered by the
            // component update.
            if (info.Color == null || info.Color.Value == newSkinColor)
                continue;

            humanoid.Comp.CustomBaseLayers[layer] = info with { Color = newSkinColor };
            updated = true;
        }

        var partQuery = _entManager.EntityQueryEnumerator<BodyPartAppearanceComponent, BodyPartComponent>();
        while (partQuery.MoveNext(out var partUid, out var partAppearance, out var part))
        {
            if (part.Body is not { Valid: true } partBody || partBody != humanoid.Owner)
                continue;
            if (partAppearance.Color is not { } partColor || partColor == newSkinColor)
                continue;

            partAppearance.Color = newSkinColor;
            Dirty(partUid, partAppearance);
            updated = true;
        }

        if (updated)
            Dirty(humanoid, humanoid.Comp);
    }

    private void UpdateMarkings(Entity<HumanoidAppearanceComponent> humanoid, UniqueIdentifiersData uniqueIdentifiers)
    {
        var markingSet = humanoid.Comp.MarkingSet;
        var markingPrototypes = _markingIndexer.GetAllMarkingPrototypes();

        _ensureMarking.UpdateMarkingCategory(humanoid, markingSet, MarkingCategories.Hair, uniqueIdentifiers.HairColorR, uniqueIdentifiers.HairColorG, uniqueIdentifiers.HairColorB, uniqueIdentifiers.HairStyle, humanoid.Comp.Species, markingPrototypes, uniqueIdentifiers.SecondaryHairColorR, uniqueIdentifiers.SecondaryHairColorG, uniqueIdentifiers.SecondaryHairColorB);
        _ensureMarking.UpdateMarkingCategory(humanoid, markingSet, MarkingCategories.FacialHair, uniqueIdentifiers.BeardColorR, uniqueIdentifiers.BeardColorG, uniqueIdentifiers.BeardColorB, uniqueIdentifiers.BeardStyle, humanoid.Comp.Species, markingPrototypes);
        // Stacked categories are applied layer by layer so customizations
        // spread across several slots (e.g. two horn layers) survive the
        // injection instead of being wiped down to a single marking.
        foreach (var (category, colorGroup, styleName) in MarkingLayerGroups)
            _ensureMarking.UpdateMarkingCategoryLayers(humanoid, markingSet, category,
                BuildMarkingLayers(uniqueIdentifiers, colorGroup, styleName),
                humanoid.Comp.Species, markingPrototypes);
    }

    private static (string[] Style, string[] ColorR, string[] ColorG, string[] ColorB)[] BuildMarkingLayers(
        UniqueIdentifiersData uniqueIdentifiers, string colorGroup, string styleName)
    {
        var layers = new List<(string[] Style, string[] ColorR, string[] ColorG, string[] ColorB)>();
        for (var slot = 1; slot <= MaxMarkingLayers; slot++)
        {
            var suffix = slot == 1 ? string.Empty : slot.ToString();
            var style = AppearanceGene.Get(uniqueIdentifiers, styleName + suffix);
            var colorR = AppearanceGene.Get(uniqueIdentifiers, colorGroup + suffix + "R");
            var colorG = AppearanceGene.Get(uniqueIdentifiers, colorGroup + suffix + "G");
            var colorB = AppearanceGene.Get(uniqueIdentifiers, colorGroup + suffix + "B");
            if (style is not { Length: 3 } || colorR is not { Length: 3 } ||
                colorG is not { Length: 3 } || colorB is not { Length: 3 })
                continue;

            layers.Add((style, colorR, colorG, colorB));
        }

        return layers.ToArray();
    }

    private void UpdateEyeColor(Entity<HumanoidAppearanceComponent> humanoid, UniqueIdentifiersData uniqueIdentifiers)
    {
        if (uniqueIdentifiers.EyeColorR.Length < 2 ||
            uniqueIdentifiers.EyeColorG.Length < 2 ||
            uniqueIdentifiers.EyeColorB.Length < 2)
            return;

        humanoid.Comp.EyeColor = HexToColor(
            uniqueIdentifiers.EyeColorR, uniqueIdentifiers.EyeColorG, uniqueIdentifiers.EyeColorB);
    }

    private void UpdateGender(Entity<HumanoidAppearanceComponent> humanoid, UniqueIdentifiersData uniqueIdentifiers)
    {
        int[] values = uniqueIdentifiers.Gender
            .Select(hex => Convert.ToInt32(hex, 16))
            .ToArray();

        // Gender defaults to an empty array; indexing it must never abort the
        // caller, or the final Dirty below would be skipped and the client
        // would never receive the already-applied skin color.
        if (values.Length < 3)
            return;

        var (gender, sex) = (values[0], values[1], values[2]) switch
        {
            ( <= 0x5, <= 0x7, <= 0x3) => (Gender.Female, Sex.Female),
            ( < 0x8, <= 0x7, < 0x9) => (Gender.Male, Sex.Male),
            ( >= 0x8, >= 0x7, >= 0x9) => (Gender.Neuter, Sex.Unsexed),
            _ => (Gender.Neuter, Sex.Unsexed)
        };

        // Go through the shared appearance API instead of writing the fields
        // directly: SetSex raises SexChangedEvent, which reloads the vocal
        // emote sounds for the new sex (the feminine voice), and both setters
        // dirty the component so clients receive the change.
        _humanoidAppearance.SetGender(humanoid.Owner, gender, true, humanoid.Comp);
        _humanoidAppearance.SetSex(humanoid.Owner, sex, true, humanoid.Comp);

        // Grammar and identity keep their own copies of the gender. Refresh
        // them so examine/pronouns switch too ("é uma humana", "uma roedora
        // jovem") instead of staying on the old masculine form.
        if (_entManager.TryGetComponent<GrammarComponent>(humanoid.Owner, out var grammar))
            _grammar.SetGender((humanoid.Owner, grammar), gender);
        _identity.QueueIdentityUpdate(humanoid.Owner);
    }

    private void UpdateScale(Entity<HumanoidAppearanceComponent> humanoid, UniqueIdentifiersData uniqueIdentifiers)
    {
        if (int.TryParse(string.Concat(uniqueIdentifiers.Height), out var height)
            && int.TryParse(string.Concat(uniqueIdentifiers.Width), out var width))
            _humanoidAppearance.SetScale(humanoid.Owner, new global::System.Numerics.Vector2(width / 100f, height / 100f), true, humanoid.Comp);
    }

    private static string[] ScaleToGenes(float value)
        => Math.Clamp((int) MathF.Round(value * 100f), 1, 999).ToString("D3").Select(c => c.ToString()).ToArray();
    #endregion Modify U.I.

    #region Modify S.E.
    private void TryChangeStructuralEnzymes(Entity<DnaModifierComponent> ent, bool showMessages = true)
    {
        if (ent.Comp.EnzymesPrototypes == null)
            return;

        var genes = ent.Comp.EnzymesPrototypes;
        var messagesToShow = new List<string>();
        // Recipe results only activate after the combine tab unlocks them.
        // Reconcile the flag here too so no path (saved samples, injectors,
        // prototypes or a malformed client request) can leave one active.
        foreach (var gene in genes)
        {
            if (gene.Active &&
                IsRecipeResult(gene.EnzymesPrototypeId) &&
                !IsGeneDiscovered(gene.EnzymesPrototypeId))
                gene.Active = false;
        }
        // Reconcile exclusions for the injector path. The injector sets
        // `Active` directly without consulting Conflicts/Removes (unlike
        // SetGeneActive), so here:
        // 1. deactivate every active gene that is in the `removes` list of an
        //    incoming active gene; then
        // 2. refuse activation of every incoming gene whose `conflicts` list
        //    contains a gene that is still active.
        // The removal loop below then strips their components like a normal
        // deactivation.
        foreach (var gene in genes)
        {
            if (!gene.Active ||
                !_prototype.TryIndex<StructuralEnzymesPrototype>(gene.EnzymesPrototypeId, out var geneProto) ||
                geneProto.Removes.Count == 0)
                continue;

            foreach (var removedId in geneProto.Removes)
            {
                var removed = genes.FirstOrDefault(g => g.EnzymesPrototypeId == removedId);
                if (removed != null && removed.Active)
                    removed.Active = false;
            }
        }
        foreach (var gene in genes)
        {
            if (!gene.Active)
                continue;

            if (!_prototype.TryIndex<StructuralEnzymesPrototype>(gene.EnzymesPrototypeId, out var geneProto) ||
                geneProto.Conflicts.Count == 0)
                continue;

            foreach (var conflictId in geneProto.Conflicts)
            {
                var conflicting = genes.FirstOrDefault(g => g.EnzymesPrototypeId == conflictId);
                if (conflicting == null || !conflicting.Active)
                    continue;

                gene.Active = false;
                break;
            }
        }
        // Remove before adding, so upgrades sharing a component (Hulk -> Ork) get new settings.
        foreach (var id in ent.Comp.GeneComponents.Keys.ToArray())
        {
            if (genes.Any(g => g.EnzymesPrototypeId == id && g.Active))
                continue;
            if (_prototype.TryIndex<StructuralEnzymesPrototype>(id, out var prototype))
                ApplyGeneTraits(ent, prototype, false);
            if (ent.Comp.GeneComponents.Remove(id, out var owned))
            {
                foreach (var type in owned)
                {
                    var other = ent.Comp.GeneComponents.FirstOrDefault(pair => pair.Key != id &&
                        _prototype.Index<StructuralEnzymesPrototype>(pair.Key).AddComponent?.Any(c => c.Value.Component.GetType() == type) == true);
                    if (other.Value != null)
                        other.Value.Add(type);
                    else if (!ent.Comp.InitialAbilities.Contains(type))
                    {
                        // The wheelchair trait buckles the player on map init.
                        // Removing the component alone would leave them stuck
                        // in the wheelchair after the paralysis is cured.
                        if (type == typeof(BuckleOnMapInitComponent))
                            ReleaseTraitWheelchair(ent.Owner);

                        RemComp(ent, type);

                        // MovementImpaired only modifies the cached speed when
                        // it receives a refresh; without this the player keeps
                        // limping after the gene is cleared.
                        if (type == typeof(MovementImpairedComponent))
                            _movementSpeed.RefreshMovementSpeedModifiers(ent);
                    }
                }
            }
            ent.Comp.AppliedGenes.Remove(id);
        }
        foreach (var gene in genes)
        {
            var id = gene.EnzymesPrototypeId;
            if (!gene.Active || id == StructuralEnzymesIndexerSystem.SpeciesGene ||
                IsRecipeResult(id) && !IsGeneDiscovered(id) ||
                ent.Comp.AppliedGenes.Contains(id) || ent.Comp.GeneComponents.ContainsKey(id) ||
                !_prototype.TryIndex<StructuralEnzymesPrototype>(id, out var prototype))
                continue;
            var owned = new HashSet<Type>();
            if (prototype.AddComponent != null)
            {
                foreach (var entry in prototype.AddComponent)
                    if (!HasComp(ent, entry.Value.Component.GetType()))
                        owned.Add(entry.Value.Component.GetType());
                EntityManager.AddComponents(ent, prototype.AddComponent, false);
            }
            // Trait genes must bring the trait's own components back when
            // they are re-enabled after a cure. The trait may use components
            // that differ from the gene prototype (e.g. Deaf vs Deafness).
            if (ent.Comp.IntrinsicGenes.Contains(id) && TryGetTraitGene(id, out var trait))
            {
                foreach (var entry in trait.Components)
                    owned.Add(entry.Value.Component.GetType());
                EntityManager.AddComponents(ent, trait.Components, false);
            }
            ent.Comp.GeneComponents[id] = owned;
            ent.Comp.AppliedGenes.Add(id);
            ApplyGeneTraits(ent, prototype, true);
            if (showMessages && !string.IsNullOrWhiteSpace(prototype.Message))
                messagesToShow.Add(prototype.Message);
            _admin.Add(LogType.Action, LogImpact.Medium, $"{ToPrettyString(ent):user} acquires gene '{id}'.");
        }
        if (showMessages && messagesToShow.Count > 0)
            ShowMessagesWithDelay(ent.Owner, messagesToShow);
        var instability = ent.Comp.AppliedGenes
            .Where(id => genes.All(g => g.EnzymesPrototypeId != id || !g.Dormant))
            .Sum(id => _prototype.Index<StructuralEnzymesPrototype>(id).CostInstability);
        UpdateInstability(ent, ent.Comp, instability);
        var species = genes.FirstOrDefault(g => g.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene);
        // The synthetic species gene is the only thing allowed to create the
        // humanoid form. Ordinary gene injections must never humanize an
        // animal merely because it has an upper/lowest pair configured.
        // Keep the inactive path only for a form previously created by this
        // gene, so disabling Species can still restore the original animal.
        var restoringAnimal = species is { Active: false } && HasComp<DnaLowestComponent>(ent);
        if (species is not null && (species.Active || restoringAnimal))
            TryChangeLastBlock(ent, ent.Comp, species);
    }

    /// <summary>
    /// Unbuckles a player from the wheelchair spawned by the WheelchairBound
    /// trait before its component is removed. Only the prototype declared by
    /// the component is released, so a chair the player found is untouched.
    /// </summary>
    private void ReleaseTraitWheelchair(EntityUid uid)
    {
        if (!TryComp<BuckleOnMapInitComponent>(uid, out var buckleOnMapInit) ||
            !TryComp<BuckleComponent>(uid, out var buckle) ||
            buckle.BuckledTo is not { } strap ||
            !TryComp<MetaDataComponent>(strap, out var meta) ||
            meta.EntityPrototype?.ID != buckleOnMapInit.Prototype.Id)
            return;

        // Unbuckle directly: TryUnbuckle would wait for BuckleComponent.Delay,
        // and a gene cleared right after the trait was applied must still cure.
        _buckle.Unbuckle((uid, buckle), uid);
    }

    private void TryChangeLastBlock(EntityUid target, DnaModifierComponent component, EnzymesPrototypeInfo enzyme)
    {
        if (!_speciesTransitions.Add(target))
            return;

        try
        {
            TryChangeLastBlockCore(target, component, enzyme);
        }
        finally
        {
            _speciesTransitions.Remove(target);
        }
    }

    private void TryChangeLastBlockCore(EntityUid target, DnaModifierComponent component, EnzymesPrototypeInfo enzyme)
    {
        // Species replacement can be reached more than once in the same tick
        // while components are being rebuilt. Never create a second replacement
        // for an entity that is already being removed.
        if (TerminatingOrDeleted(target))
            return;

        if (string.IsNullOrEmpty(component.Upper) || string.IsNullOrEmpty(component.Lowest))
            return;

        if (!TryComp<MetaDataComponent>(target, out var meta))
            return;

        // The previous form is kept paused on the private genetics map while
        // the replacement is active. It must never be processed again by a
        // later DNA refresh, otherwise every refresh would spawn another form.
        if (meta.EntityPaused)
            return;

        _container.TryGetContainingContainer(target, out var targetContainer);

        if (!enzyme.Active)
        {
            if (meta.EntityPrototype?.ID == component.Lowest)
                return;

            if (!HasComp<HumanoidAppearanceComponent>(target))
                return;

            // Zero add an entity
            _buckle.TryUnbuckle(target, target, true);
            var child = _entManager.SpawnEntity(component.Lowest, Transform(target).Coordinates);
            if (TryComp<DamageableComponent>(child, out var damageParent)
                && _mobThreshold.GetScaledDamage(target, child, out var damage, out _) && damage != null)
            {
                _damage.TryChangeDamage(child, damage, true);
            }

            var lowest = EnsureComp<DnaLowestComponent>(child);
            lowest.Parent = target;
            lowest.OriginalUniqueIdentifiers = CloneUniqueIdentifiers(component.UniqueIdentifiers);
            lowest.OriginalEnzymesPrototypes = CloneEnzymesPrototypes(component.EnzymesPrototypes);

            // First undress
            if (_inventory.TryGetContainerSlotEnumerator(target, out var enumerator))
            {
                while (enumerator.MoveNext(out var slot))
                {
                    _inventory.TryUnequip(target, slot.ID, true, true);
                }
            }

            foreach (var held in _hands.EnumerateHeld(target))
            {
                _hands.TryDrop(target, held);
            }

            // Second customization
            if (TryComp(target, out MetaDataComponent? targetMeta))
                _metaData.SetEntityName(child, targetMeta.EntityName);

            if (_mindSystem.TryGetMind(target, out var mindId, out var mind))
                _mindSystem.TransferTo(mindId, child, mind: mind);

            if (TryComp(target, out DnaComponent? targetDna))
                EnsureComp<DnaComponent>(child).DNA = targetDna.DNA;

            var childDnaModifier = EnsureComp<DnaModifierComponent>(child);
            childDnaModifier.UniqueIdentifiers = CloneUniqueIdentifiers(component.UniqueIdentifiers);
            childDnaModifier.EnzymesPrototypes = component.EnzymesPrototypes?.Select(e => (EnzymesPrototypeInfo)e.Clone()).ToList();
            childDnaModifier.IntrinsicGenes = new HashSet<string>(component.IntrinsicGenes);
            childDnaModifier.Instability = component.Instability;
            childDnaModifier.Upper = component.Upper;
            childDnaModifier.Lowest = component.Lowest;

            Dirty(child, childDnaModifier);
            ChangeDna(child, showMessages: false);

            _admin.Add(LogType.Action, LogImpact.High, $"{ToPrettyString(target):user} gene down up a step.");

            // Third clearing
            EnsurePausedMap();
            if (PausedMap != null)
            {
                _transform.SetParent(target, Transform(target), PausedMap.Value);
                _metaData.SetEntityPaused(target, true, meta);
            }

            if (targetContainer != null)
            {
                _container.Insert(child, targetContainer);
            }
        }
        else
        {
            if (meta.EntityPrototype?.ID == component.Upper)
                return;

            // Minus one check parent
            if (TryComp<DnaLowestComponent>(target, out var dnaLowest) && dnaLowest.Parent != null)
            {
                var parent = dnaLowest.Parent.Value;
                if (_inventory.TryGetContainerSlotEnumerator(target, out var enumeratorLowest))
                {
                    while (enumeratorLowest.MoveNext(out var slot))
                    {
                        _inventory.TryUnequip(target, slot.ID, true, true);
                    }
                }

                foreach (var held in _hands.EnumerateHeld(target))
                {
                    _hands.TryDrop(target, held);
                }

                foreach (var held in _hands.EnumerateHeld(target))
                {
                    _hands.TryDrop(target, held);
                    _hands.TryPickupAnyHand(parent, held, checkActionBlocker: false);
                }

                if (_mindSystem.TryGetMind(target, out var mindIdLowest, out var mindLowest))
                    _mindSystem.TransferTo(mindIdLowest, parent, mind: mindLowest);

                if (TryComp<DamageableComponent>(parent, out var parentDamage)
                    && _mobThreshold.GetScaledDamage(target, parent, out var damageLowest, out _) && damageLowest != null)
                {
                    _damage.TryChangeDamage(parent, damageLowest, true);
                }

                if (TryComp<DnaModifierComponent>(parent, out var dnaModifier))
                {
                    dnaModifier.UniqueIdentifiers = CloneUniqueIdentifiers(dnaLowest.OriginalUniqueIdentifiers ?? component.UniqueIdentifiers);
                    dnaModifier.EnzymesPrototypes = CloneEnzymesPrototypes(dnaLowest.OriginalEnzymesPrototypes ?? component.EnzymesPrototypes);
                    // We are restoring the upper form, so its species gene must
                    // be active even though the sample captured while turning
                    // the gene off stored it as inactive.
                    if (dnaModifier.EnzymesPrototypes != null)
                    {
                        foreach (var restored in dnaModifier.EnzymesPrototypes)
                        {
                            if (restored.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene)
                                restored.Active = true;
                        }
                    }

                    dnaModifier.IntrinsicGenes = new HashSet<string>(component.IntrinsicGenes);
                    dnaModifier.Instability = component.Instability;
                    dnaModifier.Upper = component.Upper;
                    dnaModifier.Lowest = component.Lowest;

                    Dirty(parent, dnaModifier);
                    ChangeDna(parent, showMessages: false);
                }

                var parentXform = Transform(parent);
                _transform.SetCoordinates(parent, parentXform, Transform(target).Coordinates);
                _transform.AttachToGridOrMap(parent, parentXform);

                _metaData.SetEntityPaused(target, true, meta);
                _entManager.DeleteEntity(target);

                if (targetContainer != null)
                {
                    _container.Insert(parent, targetContainer);
                }
                return;
            }

            // Zero add an entity
            _buckle.TryUnbuckle(target, target, true);
            var child = _entManager.SpawnEntity(component.Upper, Transform(target).Coordinates);
            if (TryComp<DamageableComponent>(child, out var damageParent)
                && _mobThreshold.GetScaledDamage(target, child, out var damage, out _) && damage != null)
            {
                _damage.TryChangeDamage(child, damage, true);
            }

            // First undress
            if (_inventory.TryGetContainerSlotEnumerator(target, out var enumerator))
            {
                while (enumerator.MoveNext(out var slot))
                {
                    _inventory.TryUnequip(target, slot.ID, true, true);
                }
            }

            foreach (var held in _hands.EnumerateHeld(target))
            {
                _hands.TryDrop(target, held);
            }

            // Second customization
            if (TryComp(target, out MetaDataComponent? targetMeta))
                _metaData.SetEntityName(child, targetMeta.EntityName);

            if (_mindSystem.TryGetMind(target, out var mindId, out var mind))
                _mindSystem.TransferTo(mindId, child, mind: mind);

            if (TryComp(target, out DnaComponent? targetDna))
                EnsureComp<DnaComponent>(child).DNA = targetDna.DNA;

            EnsureComp<DnaModifiedComponent>(child);

            var childDnaModifier = EnsureComp<DnaModifierComponent>(child);
            childDnaModifier.UniqueIdentifiers = component.UniqueIdentifiers;
            childDnaModifier.EnzymesPrototypes = component.EnzymesPrototypes?.ToList();
            childDnaModifier.IntrinsicGenes = new HashSet<string>(component.IntrinsicGenes);
            childDnaModifier.Instability = component.Instability;
            childDnaModifier.Upper = component.Upper;
            childDnaModifier.Lowest = component.Lowest;

            Dirty(child, childDnaModifier);
            ChangeDna(child, showMessages: false);

            _admin.Add(LogType.Action, LogImpact.High, $"{ToPrettyString(target):user} gene went up a step.");

            // Third clearing
            // Hide the old form before deleting it so PVS cannot send both the
            // monkey and its replacement during the same update.
            _metaData.SetEntityPaused(target, true, meta);
            _entManager.DeleteEntity(target); // Bye

            if (targetContainer != null)
            {
                _container.Insert(child, targetContainer);
            }
        }
    }

    private void ShowMessagesWithDelay(EntityUid target, List<string> messages)
    {
        if (!TryComp<ActorComponent>(target, out _))
            return;

        var delay = TimeSpan.Zero;
        foreach (var message in messages)
        {
            var text = Loc.GetString(message);
            Timer.Spawn(delay, () =>
            {
                if (TerminatingOrDeleted(target) || !TryComp<ActorComponent>(target, out var actor))
                    return;

                _prayerSystem.SendSubtleMessage(actor.PlayerSession, actor.PlayerSession, string.Empty, text);
            });
            delay += TimeSpan.FromSeconds(2);
        }
    }

    #endregion Modify S.E.

    #region Chemistry
    private void OnTryCureDnaDisease(EntityUid uid, DnaModifierComponent component, CureDnaDiseaseAttemptEvent args)
    {
        if (component.EnzymesPrototypes == null)
            return;

        foreach (var enzyme in component.EnzymesPrototypes)
        {
            if (!_prototype.TryIndex<StructuralEnzymesPrototype>(enzyme.EnzymesPrototypeId, out var enzymePrototype))
                continue;

            if (enzymePrototype.Category == GeneticCategoryPrototype.Disease)
            {
                enzyme.Active = false;
            }
        }

        TryChangeStructuralEnzymes((uid, component));

        Dirty(uid, component);
    }

    private void OnTryMutateDna(EntityUid uid, DnaModifierComponent component, MutateDnaAttemptEvent args)
    {
        if (component.EnzymesPrototypes == null)
            return;

        foreach (var enzyme in component.EnzymesPrototypes)
        {
            // Recipe results only unlock through the combine tab.
            if (enzyme.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene)
            {
                enzyme.Active = true;
                continue;
            }

            if (IsRecipeResult(enzyme.EnzymesPrototypeId) ||
                !_prototype.TryIndex<StructuralEnzymesPrototype>(enzyme.EnzymesPrototypeId, out var enzymePrototype))
                continue;

            if (enzymePrototype.Category == GeneticCategoryPrototype.Disease)
            {
                enzyme.Active = true;
            }
        }

        TryChangeStructuralEnzymes((uid, component));

        Dirty(uid, component);
    }
    #endregion

    private void OnDamageChanged(EntityUid uid, DnaModifierComponent component, DamageChangedEvent args)
    {
        if (args.DamageDelta != null && args.DamageIncreased)
            TryAwakenDormantFromDamage(uid, component, args.DamageDelta);

        if (args.DamageDelta == null || !args.DamageIncreased || !args.DamageDelta.DamageDict.ContainsKey("Radiation"))
            return;

        var radiationDamage = args.DamageDelta.DamageDict["Radiation"];
        if (radiationDamage < 1f)
            return;

        if (component.EnzymesPrototypes == null)
            return;

        if (_random.Prob(0.05f))
        {
            int countToModify = 1;

            var diseaseEnzymes = component.EnzymesPrototypes
                .Where(enzyme =>
                {
                    // Recipe results must never come from a random mutation.
                    if (IsRecipeResult(enzyme.EnzymesPrototypeId) ||
                        !_prototype.TryIndex<StructuralEnzymesPrototype>(enzyme.EnzymesPrototypeId, out var enzymePrototype))
                        return false;

                    return enzymePrototype.Category == GeneticCategoryPrototype.Disease;
                })
                .ToList();

            var enzymesToModify = diseaseEnzymes
                .OrderBy(_ => _random.Next())
                .Take(countToModify)
                .ToList();

            foreach (var enzyme in enzymesToModify)
            {
                enzyme.Active = true;
            }

            TryChangeStructuralEnzymes((uid, component));

            Dirty(uid, component);
        }
    }
}



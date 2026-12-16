using System.Linq;
using Content.Shared.Genetics.Systems;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.DoAfter;
using Content.Shared.Genetics;
using Content.Shared.Interaction;
using Robust.Shared.GameObjects;
using Robust.Server.Audio;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server.Genetics.System;

public sealed partial class DnaModifierSystem
{
    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfterSystem = default!;

    private static readonly ProtoId<DamageTypePrototype> Damage = "Poison";

    private void InitializeInjector()
    {
        SubscribeLocalEvent<DnaModifierInjectorComponent, AfterInteractEvent>(OnAfterInteract);
        SubscribeLocalEvent<DnaModifierInjectorComponent, DnaInjectorDoAfterEvent>(OnDoAfter);

        SubscribeLocalEvent<DnaModifierCleanRandomizeComponent, ComponentStartup>(OnCleanRandomize);
        SubscribeLocalEvent<DnaModifierActivateAllComponent, ComponentStartup>(OnActivateAll);
    }

    public void OnFillingInjector(EntityUid injector, UniqueIdentifiersData? uniqueIdentifiers,
        List<EnzymesPrototypeInfo>? enzymesPrototypes, string? uniqueIdentifierField = null,
        string[]? uniqueIdentifierFields = null, bool transferSpecies = false)
    {
        if (!TryComp(injector, out DnaModifierInjectorComponent? comp))
            return;

        if (uniqueIdentifiers == null && enzymesPrototypes == null)
            return;

        comp.UniqueIdentifiers = uniqueIdentifiers != null
            ? CloneUniqueIdentifiers(uniqueIdentifiers)
            : null;

        comp.EnzymesPrototypes = enzymesPrototypes != null
            ? CloneEnzymesPrototypes(enzymesPrototypes)
            : null;
        comp.UniqueIdentifierField = uniqueIdentifierField;
        comp.UniqueIdentifierFields = uniqueIdentifierFields?.ToList();
        // Ordinary gene samples must never carry the synthetic species gene:
        // the donor's Species block always reflects its current form, which
        // would change the target's body as a side effect of an unrelated
        // injection. Only a complete saved sample (whose Species block records
        // the donor's form) or an explicit Species block injector may do that.
        comp.TransferSpecies = transferSpecies;

        Dirty(injector, comp);
    }

    private void OnAfterInteract(Entity<DnaModifierInjectorComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target == null)
            return;

        var user = args.User;
        _doAfterSystem.TryStartDoAfter(new DoAfterArgs(EntityManager, user, TimeSpan.FromSeconds(5f),
            new DnaInjectorDoAfterEvent(), args.Used, target: args.Target.Value, used: args.Used)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            MovementThreshold = 0.01f,
            NeedHand = false
        });

        args.Handled = true;
    }

    private void OnDoAfter(EntityUid uid, DnaModifierInjectorComponent component, DnaInjectorDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || !args.Used.HasValue || !args.Target.HasValue)
            return;

        TryDoInject((uid, component), args.Target.Value);

        args.Handled = true;
    }

    private bool TryDoInject(Entity<DnaModifierInjectorComponent> ent, EntityUid target)
    {
        if (ent.Comp.UniqueIdentifiers == null && ent.Comp.EnzymesPrototypes == null)
            return false;

        if (!TryComp(target, out DnaModifierComponent? dnaModifier))
            return false;

        if (ent.Comp.UniqueIdentifiers != null)
        {
            if (ent.Comp.UniqueIdentifierFields is { Count: > 0 } fields)
            {
                if (dnaModifier.UniqueIdentifiers is not { } current)
                    return false;

                foreach (var field in fields)
                {
                    if (!AppearanceGene.Copy(ent.Comp.UniqueIdentifiers, current, field))
                        return false;
                }
            }
            else if (ent.Comp.UniqueIdentifierField is { } field)
            {
                if (dnaModifier.UniqueIdentifiers is not { } current ||
                    !AppearanceGene.Copy(ent.Comp.UniqueIdentifiers, current, field))
                    return false;
            }
            else
            {
                dnaModifier.UniqueIdentifiers = CloneUniqueIdentifiers(ent.Comp.UniqueIdentifiers);
            }
        }

        EnzymesPrototypeInfo? transferredSpecies = null;
        if (ent.Comp.EnzymesPrototypes != null)
        {
            foreach (var incoming in ent.Comp.EnzymesPrototypes)
            {
                // Ordinary samples must never drag the donor's Species block
                // along; only complete samples or an explicit Species injector
                // may transfer it (see OnInjectorPressed/OnInjectBlockPressed).
                if (incoming.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene &&
                    !ent.Comp.TransferSpecies)
                    continue;

                var existing = dnaModifier.EnzymesPrototypes?.FirstOrDefault(g => g.EnzymesPrototypeId == incoming.EnzymesPrototypeId);
                if (existing == null)
                    continue;

                existing.Active = incoming.Active;

                if (incoming.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene)
                    transferredSpecies = incoming;
            }
        }

        Dirty(target, dnaModifier);

        // Defer the component work to the next tick so PVS does not serialize
        // newly-created components as delta state in the same tick.
        Timer.Spawn(0, () =>
        {
            if (!Exists(target))
                return;

            // Species is not an ordinary trait: route it through the sample
            // path so both promotion and demotion actually swap the entity.
            if (transferredSpecies == null)
            {
                ChangeDna(target);
                return;
            }

            if (TryComp<DnaModifierComponent>(target, out var currentDna))
                ChangeDna((target, currentDna), new EnzymeInfo
                {
                    Info = new List<EnzymesPrototypeInfo> { transferredSpecies }
                });
        });

        _audio.PlayPvs(ent.Comp.InjectSound, target);

        var damage = new DamageSpecifier { DamageDict = { { Damage, 5 } } };
        _damage.TryChangeDamage(target, damage, true);

        _entManager.DeleteEntity(ent);

        return true;
    }

    /// <summary>
    /// Generating pure SE
    /// </summary>
    private void OnCleanRandomize(Entity<DnaModifierCleanRandomizeComponent> ent, ref ComponentStartup args)
    {
        if (!TryComp<DnaModifierInjectorComponent>(ent, out var injector))
            return;

        var enzymesPrototypes = _enzymesIndexer.GetAllEnzymesPrototypes();
        var uniqueEnzymesPrototypes = new List<EnzymesPrototypeInfo>();
        foreach (var enzymePrototype in enzymesPrototypes)
        {
            var uniqueEnzyme = new EnzymesPrototypeInfo
            {
                EnzymesPrototypeId = enzymePrototype.EnzymesPrototypeId,
                Order = enzymePrototype.Order,
                Active = enzymePrototype.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene
            };

            uniqueEnzymesPrototypes.Add(uniqueEnzyme);
        }

        injector.EnzymesPrototypes = uniqueEnzymesPrototypes;
    }

    private void OnActivateAll(Entity<DnaModifierActivateAllComponent> ent, ref ComponentStartup args)
    {
        if (!TryComp<DnaModifierInjectorComponent>(ent, out var injector))
            return;

        var enzymesPrototypes = _enzymesIndexer.GetAllEnzymesPrototypes();
        injector.EnzymesPrototypes = enzymesPrototypes
            .Where(enzyme => !IsRecipeResult(enzyme.EnzymesPrototypeId))
            .Select(enzyme => new EnzymesPrototypeInfo
            {
                EnzymesPrototypeId = enzyme.EnzymesPrototypeId,
                Order = enzyme.Order,
                Active = true
            })
            .ToList();
    }
}

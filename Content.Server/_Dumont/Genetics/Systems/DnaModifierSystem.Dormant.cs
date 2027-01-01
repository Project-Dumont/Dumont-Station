// SPDX-License-Identifier: AGPL-3.0-or-later
using Content.Server.Atmos.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Temperature.Components;
using Content.Shared.Atmos;
using Content.Shared.Damage;
using Content.Shared.Database;
using Content.Shared.Genetics;
using Robust.Shared.Light;

namespace Content.Server.Genetics.System;

public sealed partial class DnaModifierSystem
{
    private const float DormantCheckInterval = 0.5f;
    private const float DarknessThreshold = 0.1f;

    [Dependency] private readonly AtmosphereSystem _atmosphere = default!;
    [Dependency] private readonly LightLevelSystem _lightLevel = default!;

    private float _dormantTimer;

    /// <summary>
    /// Polls the non-damage triggers (darkness, cold and heat). Damage-based
    /// triggers are handled by <see cref="OnDamageChanged"/>.
    /// </summary>
    private void UpdateDormantGenes(float frameTime)
    {
        _dormantTimer -= frameTime;
        if (_dormantTimer > 0f)
            return;

        _dormantTimer = DormantCheckInterval;

        var query = EntityQueryEnumerator<DnaModifierComponent>();
        while (query.MoveNext(out var uid, out var component))
        {
            if (component.EnzymesPrototypes == null)
                continue;

            foreach (var gene in component.EnzymesPrototypes)
            {
                // A woken dormant gene keeps its Dormant flag (so the UI border
                // stays), but its Active flag prevents it from waking again.
                if (!gene.Dormant || gene.Active || !MatchesState(uid, gene.DormantTrigger))
                    continue;

                AwakenDormantGene((uid, component), gene);
                break;
            }
        }
    }

    private bool MatchesState(EntityUid uid, DormantGeneTrigger trigger)
    {
        switch (trigger)
        {
            case DormantGeneTrigger.Vacuum:
                return IsInVacuum(uid) &&
                       TryComp<BarotraumaComponent>(uid, out var barotrauma) &&
                       barotrauma.TakingDamage;
            case DormantGeneTrigger.Darkness:
                return _lightLevel.CalculateLightLevel(uid) <= DarknessThreshold;
            case DormantGeneTrigger.Cold:
                return TryComp<TemperatureComponent>(uid, out var coldTemperature) &&
                       coldTemperature.CurrentTemperature <= coldTemperature.ColdDamageThreshold;
            case DormantGeneTrigger.Heat:
                return TryComp<TemperatureComponent>(uid, out var hotTemperature) &&
                       hotTemperature.CurrentTemperature >= hotTemperature.HeatDamageThreshold;
            default:
                return false;
        }
    }

    private void TryAwakenDormantFromDamage(EntityUid uid, DnaModifierComponent component, DamageSpecifier delta)
    {
        if (component.EnzymesPrototypes == null)
            return;

        foreach (var gene in component.EnzymesPrototypes)
        {
            if (!gene.Dormant || gene.Active || !MatchesDamageTrigger(uid, gene.DormantTrigger, delta))
                continue;

            AwakenDormantGene((uid, component), gene);
            break;
        }
    }

    private bool MatchesDamageTrigger(EntityUid uid, DormantGeneTrigger trigger, DamageSpecifier delta)
    {
        bool Has(string type) => delta.DamageDict.TryGetValue(type, out var amount) && amount > 0;

        return trigger switch
        {
            DormantGeneTrigger.Vacuum => Has("Asphyxiation") && IsInVacuum(uid),
            DormantGeneTrigger.Asphyxiation => Has("Asphyxiation") && !IsInVacuum(uid),
            DormantGeneTrigger.Brute => Has("Blunt") || Has("Slash") || Has("Piercing"),
            DormantGeneTrigger.Burn => Has("Heat"),
            DormantGeneTrigger.Poison => Has("Poison"),
            DormantGeneTrigger.Cold => Has("Cold"),
            _ => false,
        };
    }

    private bool IsInVacuum(EntityUid uid)
    {
        if (_atmosphere.GetContainingMixture(uid) is not { } mixture)
            return true;

        return mixture.Pressure <= Atmospherics.HazardLowPressure;
    }

    private void AwakenDormantGene(Entity<DnaModifierComponent> ent, EnzymesPrototypeInfo gene)
    {
        // Keep Dormant set: the gene was born dormant and the UI uses that flag
        // to keep the lavender border after it wakes up. Active is what makes
        // the gene actually work from now on.
        gene.Active = true;

        _prototype.TryIndex<StructuralEnzymesPrototype>(gene.EnzymesPrototypeId, out var prototype);
        if (prototype is { Conflicts.Count: > 0 } && ent.Comp.EnzymesPrototypes != null)
        {
            // The dormant gene wins over genes it conflicts with; otherwise
            // TryChangeStructuralEnzymes would immediately turn it back off.
            foreach (var other in ent.Comp.EnzymesPrototypes)
            {
                if (other.EnzymesPrototypeId != gene.EnzymesPrototypeId &&
                    prototype.Conflicts.Contains(other.EnzymesPrototypeId))
                    other.Active = false;
            }
        }

        TryChangeStructuralEnzymes(ent);
        Dirty(ent, ent.Comp);

        _admin.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(ent.Owner):user} dormant gene '{gene.EnzymesPrototypeId}' awakened.");
    }
}

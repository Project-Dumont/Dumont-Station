using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Genetics;
using Robust.Shared.Prototypes;

namespace Content.Server.Genetics.System;

public sealed class RegenerationGenSystem : EntitySystem
{
    [Dependency] private readonly DamageableSystem _damage = default!;

    private static readonly ProtoId<DamageTypePrototype> BluntDamage = "Blunt";
    private static readonly ProtoId<DamageTypePrototype> HeatDamage = "Heat";
    private static readonly ProtoId<DamageTypePrototype> ToxinDamage = "Poison";
    private static readonly ProtoId<DamageTypePrototype> RadiationDamage = "Radiation";

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var regenerationQuery = EntityQueryEnumerator<RegenerationGenComponent>();
        while (regenerationQuery.MoveNext(out var uid, out var regenerationComponent))
        {
            if (regenerationComponent.NextTimeTick <= 0)
            {
                regenerationComponent.NextTimeTick = 4f;
                if (!HasComp<DamageableComponent>(uid))
                    return;

                var modifier = regenerationComponent.RegenerationModifier;
                var damage = new DamageSpecifier
                {
                    DamageDict =
                    {
                        { BluntDamage, modifier },
                        { HeatDamage, modifier },
                        { ToxinDamage, modifier },
                        { RadiationDamage, modifier },
                    }
                };
                _damage.TryChangeDamage(uid, damage, true);
            }
            regenerationComponent.NextTimeTick -= frameTime;
        }
    }
}

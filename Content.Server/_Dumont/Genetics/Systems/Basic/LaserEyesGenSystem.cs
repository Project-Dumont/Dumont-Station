using Content.Goobstation.Common.MartialArts;
using Content.Server.Weapons.Ranged.Systems;
using Content.Shared.Genetics;
using Content.Shared.Weapons.Ranged.Components;

namespace Content.Server.Genetics.System;

public sealed class LaserEyesGenSystem : EntitySystem
{
    [Dependency] private readonly GunSystem _gun = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<LaserEyesGenComponent, ComponentInit>(OnInit);
        SubscribeLocalEvent<LaserEyesGenComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<LaserEyesGenComponent, ComboAttackPerformedEvent>(OnComboAttack);
    }

    private void OnInit(Entity<LaserEyesGenComponent> ent, ref ComponentInit args)
    {
        ent.Comp.GunEntity = Spawn("GeneticLaserEyesGun", Transform(ent).Coordinates);
        // Keep the private gun at the owner so its shot sound and beam origin
        // follow the character, exactly like the laser raptor's eye weapon.
        _transform.SetParent(ent.Comp.GunEntity.Value, ent.Owner);
    }

    private void OnShutdown(Entity<LaserEyesGenComponent> ent, ref ComponentShutdown args)
    {
        if (ent.Comp.GunEntity is { } gun && Exists(gun))
            QueueDel(gun);
    }

    private void OnComboAttack(Entity<LaserEyesGenComponent> ent, ref ComboAttackPerformedEvent args)
    {
        // The gene has no action bar button. Like the raptor's laser eyes, it
        // fires as part of an attack: a shove (disarm) sends the beam toward
        // the pushed target.
        if (args.Type != ComboAttackType.Disarm || args.Target == ent.Owner)
            return;

        if (ent.Comp.GunEntity is not { } gunEntity ||
            !TryComp<GunComponent>(gunEntity, out var gun))
            return;

        _gun.AttemptShoot(ent, gunEntity, gun, Transform(args.Target).Coordinates, args.Target);
    }
}

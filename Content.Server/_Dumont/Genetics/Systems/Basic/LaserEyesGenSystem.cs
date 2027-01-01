using Content.Server.Weapons.Ranged.Systems;
using Content.Shared.CombatMode;
using Content.Shared.Genetics;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Timing;

namespace Content.Server.Genetics.System;

public sealed class LaserEyesGenSystem : EntitySystem
{
    [Dependency] private readonly GunSystem _gun = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly SharedCombatModeSystem _combatMode = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<LaserEyesGenComponent, ComponentInit>(OnInit);
        SubscribeLocalEvent<LaserEyesGenComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<LaserEyesReloadSoundComponent, GunShotEvent>(OnGunShot);
        // Right-click with empty hands or while holding an item. The client
        // sends both even without a valid target, so the beam is not limited
        // by shove range.
        SubscribeAllEvent<DisarmAttackEvent>((msg, args) => TryFireFromAttack(args, msg.Coordinates));
        SubscribeAllEvent<HeavyAttackEvent>((msg, args) => TryFireFromAttack(args, msg.Coordinates));
    }

    private void OnInit(Entity<LaserEyesGenComponent> ent, ref ComponentInit args)
    {
        ent.Comp.GunEntity = Spawn("GeneticLaserEyesGun", Transform(ent).Coordinates);
        // Keep the hidden gun on the owner so the beam origin follows them,
        // like the laser raptor's eye weapon.
        _transform.SetParent(ent.Comp.GunEntity.Value, ent.Owner);
    }

    private void OnShutdown(Entity<LaserEyesGenComponent> ent, ref ComponentShutdown args)
    {
        if (ent.Comp.GunEntity is { } gun && Exists(gun))
            QueueDel(gun);
    }

    private void TryFireFromAttack(EntitySessionEventArgs args, NetCoordinates coordinates)
    {
        if (args.SenderSession.AttachedEntity is not { } user || TerminatingOrDeleted(user) ||
            !TryComp<LaserEyesGenComponent>(user, out var gene) || !_combatMode.IsInCombatMode(user))
            return;

        TryShootLaser(user, gene, GetCoordinates(coordinates));
    }

    /// <summary>Fires the hidden gun at the given coordinates, with no target or range requirement.</summary>
    public bool TryShootLaser(EntityUid user, LaserEyesGenComponent gene, EntityCoordinates toCoordinates)
    {
        if (gene.GunEntity is not { } gun || TerminatingOrDeleted(gun) ||
            !TryComp<GunComponent>(gun, out var gunComp))
            return false;

        _gun.AttemptShoot(user, gun, gunComp, toCoordinates);
        return true;
    }

    private void OnGunShot(EntityUid uid, LaserEyesReloadSoundComponent component, ref GunShotEvent args)
    {
        // The hidden gun is not predicted, so its own shot sound never reaches
        // the shooter. Play the beam here, then the chirp once it is over.
        if (component.ShotSound is { } shot)
            _audio.PlayPvs(shot, uid);

        if (component.Sound is not { } reload)
            return;

        var user = args.User;
        Timer.Spawn(TimeSpan.FromSeconds(component.Delay), () =>
        {
            if (Exists(user))
                _audio.PlayPvs(reload, user);
        });
    }
}

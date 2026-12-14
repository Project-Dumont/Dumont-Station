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
        SubscribeAllEvent<DisarmAttackEvent>(OnDisarmAttack);
        SubscribeAllEvent<HeavyAttackEvent>(OnHeavyAttack);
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

    private void OnDisarmAttack(DisarmAttackEvent msg, EntitySessionEventArgs args)
    {
        // Empty-handed right-click. The client sends this even when there is
        // no valid shove target in range, which is what lets the beam fire at
        // any distance instead of only when a shove connects.
        TryFireFromAttack(args, msg.Coordinates);
    }

    private void OnHeavyAttack(HeavyAttackEvent msg, EntitySessionEventArgs args)
    {
        // Right-click while holding an item. Without this the beam would only
        // work with empty hands.
        TryFireFromAttack(args, msg.Coordinates);
    }

    private void TryFireFromAttack(EntitySessionEventArgs args, NetCoordinates coordinates)
    {
        if (args.SenderSession.AttachedEntity is not { } user || TerminatingOrDeleted(user))
            return;

        if (!TryComp<LaserEyesGenComponent>(user, out var gene))
            return;

        if (!_combatMode.IsInCombatMode(user))
            return;

        TryShootLaser(user, gene, GetCoordinates(coordinates));
    }

    /// <summary>
    /// Fires the private laser gun toward the given coordinates. This does not
    /// need a target and is not limited by the shove range.
    /// </summary>
    public bool TryShootLaser(EntityUid user, LaserEyesGenComponent gene, EntityCoordinates toCoordinates)
    {
        if (gene.GunEntity is not { } gunEntity || TerminatingOrDeleted(gunEntity))
            return false;

        if (!TryComp<GunComponent>(gunEntity, out var gun))
            return false;

        _gun.AttemptShoot(user, gunEntity, gun, toCoordinates);
        return true;
    }

    private void OnGunShot(EntityUid uid, LaserEyesReloadSoundComponent component, ref GunShotEvent args)
    {
        // The private gun is not predicted by the shooter's client, so the
        // gun's own predicted shot sound never reaches the shooter. Play the
        // beam sound here instead, for everyone in view.
        if (component.ShotSound is { } shotSound)
            _audio.PlayPvs(shotSound, uid);

        if (component.Sound is not { } reloadSound)
            return;

        var user = args.User;

        // Delay the chirp until the beam sound is over so the shot reads as
        // "fire, then cycle back to a ready state".
        Timer.Spawn(TimeSpan.FromSeconds(component.Delay), () =>
        {
            if (!Exists(user))
                return;

            _audio.PlayPvs(reloadSound, user);
        });
    }
}

// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

#nullable enable
using System;
using System.Linq;
using System.Numerics;
using Content.Server.CombatMode;
using Content.Server.Genetics.System;
using Content.Server.Power.Components;
using Content.Server.Weapons.Melee;
using Content.Shared.Actions.Components;
using Content.Shared.Damage;
using Content.Shared.Genetics;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Robust.Shared.GameObjects;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests.Genetics;

[TestFixture]
public sealed class DnaLaserEyesTest
{
    [Test]
    public async Task LaserEyesFiresAtRangeWithoutTarget()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var laser = server.System<LaserEyesGenSystem>();
        var melee = server.System<MeleeWeaponSystem>();
        var combat = server.System<CombatModeSystem>();
        var timing = server.ResolveDependency<IGameTiming>();
        var map = await pair.CreateTestMap();

        EntityUid human = default;
        EntityUid target = default;

        await server.WaitAssertion(() =>
        {
            human = entMan.Spawn("MobHuman", map.MapCoords);
            target = entMan.Spawn("MobHuman", map.MapCoords.Offset(new Vector2(1f, 0f)));

            var comp = entMan.GetComponent<DnaModifierComponent>(human);
            var gene = comp.EnzymesPrototypes!.Single(g =>
                g.EnzymesPrototypeId == "GeneticsLaserEyesBasic");

            gene.Active = true;
            dna.ChangeDna((human, comp));

            Assert.Multiple(() =>
            {
                Assert.That(entMan.HasComponent<LaserEyesGenComponent>(human), Is.True,
                    "the gene must install the laser eyes component");
                // The gene now behaves like the laser raptor: no action bar
                // button, the beam is fired from combat actions.
                if (entMan.TryGetComponent<ActionsComponent>(human, out var actions))
                {
                    var actionIds = actions.Actions
                        .Select(action => entMan.GetComponent<MetaDataComponent>(action).EntityPrototype?.ID)
                        .ToList();
                    Assert.That(actionIds, Does.Not.Contain("ActionGenLaserEyes"),
                        "laser eyes must not grant an action bar button");
                }
            });
        });

        // Let the dynamically spawned private gun run map init so its fire
        // rate modifiers are refreshed.
        await server.WaitRunTicks(1);

        await server.WaitAssertion(() =>
        {
            var geneComp = entMan.GetComponent<LaserEyesGenComponent>(human);
            Assert.That(geneComp.GunEntity, Is.Not.Null);

            var gun = geneComp.GunEntity!.Value;
            var gunComp = entMan.GetComponent<GunComponent>(gun);

            // The laser runs on an infinite hitscan provider: no battery means
            // no energy dependency at all, and the provider must actually
            // supply ammo for every shot.
            Assert.That(entMan.HasComponent<BatteryComponent>(gun), Is.False,
                "laser eyes must not depend on battery energy");

            var ammo = new GetAmmoCountEvent();
            entMan.EventBus.RaiseLocalEvent(gun, ref ammo);
            Assert.That(ammo.Count, Is.GreaterThan(1000),
                "laser eyes must have effectively infinite hitscan ammo");

            Assert.That(entMan.TryGetComponent<LaserEyesReloadSoundComponent>(gun, out var reloadSound), Is.True,
                "laser eyes must define a recharge sound");
            Assert.That(reloadSound!.ShotSound, Is.Not.Null,
                "the component must play the beam sound for the shooter");
            Assert.That(reloadSound.Sound, Is.Not.Null,
                "the recharge component must have an actual sound");
            Assert.That(gunComp.SoundGunshot, Is.Null,
                "the generic gun sound must stay off to avoid a duplicate SMG shot");

            Assert.That(melee.TryGetWeapon(human, out var weaponUid, out var weapon), Is.True,
                "the human needs an unarmed melee weapon to shove");
            combat.SetInCombatMode(human, true);

            var damageable = entMan.GetComponent<DamageableComponent>(target);
            var damageBefore = damageable.TotalDamage;

            // Reproduce the right-click shove exactly as the client sends it.
            // This starts the melee cooldown, which used to silently cancel the
            // beam before the fix in OnMeleeShotAttempted.
            Assert.That(melee.AttemptDisarmAttack(human, weaponUid, weapon!, target), Is.True,
                "the shove attack must be accepted");

            laser.TryShootLaser(human, geneComp, entMan.GetComponent<TransformComponent>(target).Coordinates);

            Assert.Multiple(() =>
            {
                Assert.That(gunComp.NextFire, Is.GreaterThan(timing.CurTime),
                    "shoving must trigger a laser shot");
                Assert.That(damageable.TotalDamage, Is.GreaterThan(damageBefore),
                    "the laser beam must actually hit the shoved target");
            });

            // Now fire at empty space far away: there is no target and no
            // possible shove, but the beam must still come out.
            gunComp.NextFire = TimeSpan.Zero;
            var farAway = entMan.GetComponent<TransformComponent>(human).Coordinates
                .Offset(new Vector2(8f, 0f));
            laser.TryShootLaser(human, geneComp, farAway);

            Assert.That(gunComp.NextFire, Is.GreaterThan(timing.CurTime),
                "the laser must fire at any distance without a shove target");
        });

        await pair.CleanReturnAsync();
    }
}

// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

#nullable enable
using System.Linq;
using System.Numerics;
using Content.Server.Genetics.System;
using Content.Server.CombatMode;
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
    public async Task LaserEyesFiresOnShoveWithoutActionButton()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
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
                // button, the beam is fired as part of the shove.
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

            Assert.That(melee.TryGetWeapon(human, out var weaponUid, out var weapon), Is.True,
                "the human needs an unarmed melee weapon to shove");
            combat.SetInCombatMode(human, true);

            var damageable = entMan.GetComponent<DamageableComponent>(target);
            var damageBefore = damageable.TotalDamage;

            // Reproduce the right-click shove exactly as the client sends it.
            Assert.That(melee.AttemptDisarmAttack(human, weaponUid, weapon!, target), Is.True,
                "the shove attack must be accepted");

            Assert.Multiple(() =>
            {
                Assert.That(gunComp.NextFire, Is.GreaterThan(timing.CurTime),
                    "shoving must trigger a laser shot");
                Assert.That(damageable.TotalDamage, Is.GreaterThan(damageBefore),
                    "the laser beam must actually hit the shoved target");
            });
        });

        await pair.CleanReturnAsync();
    }
}

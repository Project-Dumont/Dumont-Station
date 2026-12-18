// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

#nullable enable
using System.Linq;
using Content.Server.Genetics.System;
using Content.Shared.Genetics;
using Robust.Shared.GameObjects;
using Robust.Server.GameObjects;

namespace Content.IntegrationTests.Tests.Genetics;

[TestFixture]
public sealed class DnaAntiGlowTest
{
    [Test]
    public async Task BioscotocroniaUsesDarkAuraWithoutSubtractiveLight()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var human = entMan.Spawn("MobHuman", map.MapCoords);
            var comp = entMan.GetComponent<DnaModifierComponent>(human);
            var gene = comp.EnzymesPrototypes!.Single(g => g.EnzymesPrototypeId == "MutationAntiGlow");

            gene.Active = true;
            dna.ChangeDna((human, comp));

            Assert.Multiple(() =>
            {
                Assert.That(entMan.TryGetComponent<AntiGlowAuraComponent>(human, out var aura), Is.True,
                    "Bioscotocronia must add the visual aura");
                Assert.That(aura!.Radius, Is.EqualTo(2f), "Bioscotocronia radius must be 2");
                Assert.That(aura.Strength, Is.GreaterThan(0f), "the aura must darken the area");
                Assert.That(entMan.HasComponent<PointLightComponent>(human), Is.False,
                    "Bioscotocronia must not use a subtractive point light");
            });

            gene.Active = false;
            dna.ChangeDna((human, comp));

            Assert.That(entMan.HasComponent<AntiGlowAuraComponent>(human), Is.False,
                "removing Bioscotocronia must remove its aura");
        });

        await pair.CleanReturnAsync();
    }
}

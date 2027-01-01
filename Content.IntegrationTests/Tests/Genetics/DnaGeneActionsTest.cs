// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

#nullable enable
using System.Linq;
using Content.Server.Genetics.System;
using Content.Shared.Actions.Components;
using Content.Shared.Genetics;
using Content.Shared.Sericulture;
using Content.Shared.Spider;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Genetics;

[TestFixture]
public sealed class DnaGeneActionsTest
{
    [Test]
    public async Task WebbingGeneGrantsOneActionEachAndCleansUpOnRemoval()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var map = await pair.CreateTestMap();

        EntityUid human = default;

        static int CountActions(IEntityManager entityManager, EntityUid owner, string prototypeId)
        {
            if (!entityManager.TryGetComponent<ActionsComponent>(owner, out var actions))
                return 0;

            return actions.Actions.Count(action =>
                entityManager.GetComponent<MetaDataComponent>(action).EntityPrototype?.ID == prototypeId);
        }

        await server.WaitAssertion(() =>
        {
            human = entMan.Spawn("MobHuman", map.MapCoords);
            var comp = entMan.GetComponent<DnaModifierComponent>(human);
            var gene = comp.EnzymesPrototypes!.Single(g =>
                g.EnzymesPrototypeId == "MutationWebbingProduction");

            gene.Active = true;
            dna.ChangeDna((human, comp));

            Assert.Multiple(() =>
            {
                Assert.That(entMan.HasComponent<SpiderComponent>(human), Is.True);
                Assert.That(entMan.HasComponent<SericultureComponent>(human), Is.True);
                // The gene used to declare ActionSpiderWeb itself while the
                // SpiderComponent also granted it, producing a duplicate.
                Assert.That(CountActions(entMan, human, "ActionSpiderWeb"), Is.EqualTo(1),
                    "Aracnapneia must grant exactly one web action");
                Assert.That(CountActions(entMan, human, "ActionSericulture"), Is.EqualTo(1),
                    "Aracnapneia must grant exactly one silk action");
            });

            gene.Active = false;
            dna.ChangeDna((human, comp));

            Assert.Multiple(() =>
            {
                Assert.That(entMan.HasComponent<SpiderComponent>(human), Is.False);
                Assert.That(entMan.HasComponent<SericultureComponent>(human), Is.False);
                Assert.That(CountActions(entMan, human, "ActionSpiderWeb"), Is.EqualTo(0),
                    "removing Aracnapneia must remove the web action");
                Assert.That(CountActions(entMan, human, "ActionSericulture"), Is.EqualTo(0),
                    "removing Aracnapneia must remove the silk action");
            });
        });

        await pair.CleanReturnAsync();
    }
}

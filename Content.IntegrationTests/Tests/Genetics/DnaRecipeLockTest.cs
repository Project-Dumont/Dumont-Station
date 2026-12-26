// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Server.Genetics.System;
using Content.Server.Medical.Components;
using Content.Server.Power.Components;
using Content.Shared.Genetics;
using Content.Shared.Genetics.Systems;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Genetics;

[TestFixture]
public sealed class DnaRecipeLockTest
{
    private static HashSet<string> RecipeIds(IPrototypeManager prototypes)
        => prototypes.EnumeratePrototypes<GeneticRecipePrototype>().Select(r => r.Result).ToHashSet();

    private static List<EnzymesPrototypeInfo> RecipeGenes(DnaModifierComponent comp, HashSet<string> recipeIds)
        => comp.EnzymesPrototypes!.Where(g => recipeIds.Contains(g.EnzymesPrototypeId)).ToList();

    private static EntityUid SpawnScannedBody(EntityUid console, IEntityManager entMan,
        SharedContainerSystem containers, MapCoordinates coords)
    {
        var scanner = entMan.Spawn("MedicalScanner", coords);
        var body = entMan.Spawn("MobHuman", coords.Offset(new Vector2(0f, 1f)));
        var scannerComp = entMan.GetComponent<MedicalScannerComponent>(scanner);
        Assert.That(containers.Insert(body, scannerComp.BodyContainer), Is.True,
            "the test subject must be inside the scanner");
        entMan.GetComponent<DnaModifierConsoleComponent>(console).GeneticScanner = scanner;
        return body;
    }

    [Test]
    public async Task TestControlsKeepRecipeGenesLocked()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var sequencing = server.System<DnaModifierConsoleSystem>();
        var containers = server.System<SharedContainerSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();

        var recipeIds = new HashSet<string>();
        EntityUid direct = default;
        EntityUid console = default;
        EntityUid subject = default;

        await server.WaitAssertion(() =>
        {
            dna.ClearDiscoveredGenes();
            recipeIds = RecipeIds(prototypes);
            Assert.That(recipeIds, Is.Not.Empty, "the recipe prototypes must be loaded");

            direct = entMan.Spawn("MobHuman", map.MapCoords);
            var comp = entMan.GetComponent<DnaModifierComponent>(direct);
            var present = RecipeGenes(comp, recipeIds);
            Assert.That(present, Is.Not.Empty, "the subject must carry recipe-result blocks");

            foreach (var gene in present)
            {
                Assert.That(sequencing.IsRecipeResult(gene.EnzymesPrototypeId), Is.True,
                    $"{gene.EnzymesPrototypeId} must be recognized as a recipe result");
                Assert.That(dna.DiscoverGene(gene.EnzymesPrototypeId), Is.False,
                    $"{gene.EnzymesPrototypeId} must not be discoverable through sequencing");
            }

            // This is what the "ATIVAR TODOS OS GENES (TESTE)" button calls.
            dna.ActivateAllGenes((direct, comp));

            foreach (var gene in present)
            {
                Assert.That(gene.Active, Is.False,
                    $"{gene.EnzymesPrototypeId} must stay inactive after the test control");
                Assert.That(comp.AppliedGenes.Contains(gene.EnzymesPrototypeId), Is.False,
                    $"{gene.EnzymesPrototypeId} must not be applied to the body");
            }

            console = entMan.Spawn("DnaModifierConsole", map.MapCoords);
            entMan.GetComponent<ApcPowerReceiverComponent>(console).Powered = true;
            subject = SpawnScannedBody(console, entMan, containers,
                map.MapCoords.Offset(new Vector2(2f, 0f)));
        });

        await server.WaitAssertion(() =>
        {
            // Same event the button sends.
            entMan.EventBus.RaiseLocalEvent(console, new GeneticRevealAllMessage());
        });

        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            var comp = entMan.GetComponent<DnaModifierComponent>(subject);
            var present = RecipeGenes(comp, recipeIds);
            Assert.That(present, Is.Not.Empty);

            // The control must actually run: an ordinary gene has to become
            // active and applied, otherwise the recipe assertions below would
            // pass vacuously when the event is ignored.
            var ordinary = comp.EnzymesPrototypes!.Single(g => g.EnzymesPrototypeId == "GeneticsLaserEyesBasic");
            Assert.That(ordinary.Active, Is.True, "the test control must activate ordinary genes");
            Assert.That(comp.AppliedGenes.Contains(ordinary.EnzymesPrototypeId), Is.True,
                "the activated ordinary gene must be applied to the body");

            foreach (var gene in present)
            {
                Assert.That(sequencing.IsGeneDiscovered(gene.EnzymesPrototypeId), Is.False,
                    $"{gene.EnzymesPrototypeId} must not be revealed by the test control");
                Assert.That(gene.Active, Is.False,
                    $"{gene.EnzymesPrototypeId} must not be activated by the test control");
                Assert.That(comp.AppliedGenes.Contains(gene.EnzymesPrototypeId), Is.False,
                    $"{gene.EnzymesPrototypeId} must not be applied by the test control");
            }
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task TestControlsNeverActivateUnlockedRecipeGenes()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var containers = server.System<SharedContainerSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();

        EntityUid console = default;
        EntityUid subject = default;
        string recipeId = string.Empty;

        await server.WaitAssertion(() =>
        {
            dna.ClearDiscoveredGenes();
            console = entMan.Spawn("DnaModifierConsole", map.MapCoords);
            entMan.GetComponent<ApcPowerReceiverComponent>(console).Powered = true;
            subject = SpawnScannedBody(console, entMan, containers,
                map.MapCoords.Offset(new Vector2(2f, 0f)));

            var comp = entMan.GetComponent<DnaModifierComponent>(subject);
            var recipe = RecipeGenes(comp, RecipeIds(prototypes)).FirstOrDefault();
            Assert.That(recipe, Is.Not.Null, "the subject needs a recipe block for this test");
            recipeId = recipe!.EnzymesPrototypeId;

            // Simulate a recipe unlocked earlier by the combine tab. The
            // result is discovered but still inactive on this subject.
            Assert.That(dna.DiscoverGene(recipeId, allowRecipe: true), Is.True);
            Assert.That(recipe.Active, Is.False);
        });

        await server.WaitAssertion(() =>
        {
            entMan.EventBus.RaiseLocalEvent(console, new GeneticRevealAllMessage());
        });

        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            var comp = entMan.GetComponent<DnaModifierComponent>(subject);
            var recipe = comp.EnzymesPrototypes!.Single(g => g.EnzymesPrototypeId == recipeId);
            var ordinary = comp.EnzymesPrototypes!.Single(g => g.EnzymesPrototypeId == "GeneticsLaserEyesBasic");

            Assert.That(ordinary.Active, Is.True, "the test control must still activate ordinary genes");
            Assert.That(recipe.Active, Is.False,
                "the test control must never activate a recipe gene, even after it is unlocked");
            Assert.That(comp.AppliedGenes.Contains(recipeId), Is.False,
                "the recipe gene must not be applied by the test control");
            Assert.That(dna.IsGeneDiscovered(recipeId), Is.True,
                "the test control must not undo a recipe unlocked by combining");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task UndiscoveredRecipeGenesCannotBeActivatedDirectly()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            dna.ClearDiscoveredGenes();
            var recipeIds = RecipeIds(prototypes);
            var body = entMan.Spawn("MobHuman", map.MapCoords);
            var comp = entMan.GetComponent<DnaModifierComponent>(body);
            var recipe = comp.EnzymesPrototypes!.First(g => recipeIds.Contains(g.EnzymesPrototypeId));

            // Simulate a stale sample, injector or malformed message forcing
            // the flag. The DNA refresh must reconcile it back to inactive.
            recipe.Active = true;
            dna.ChangeDna((body, comp), showMessages: false);

            Assert.That(recipe.Active, Is.False,
                $"{recipe.EnzymesPrototypeId} must be deactivated when it was never unlocked");
            Assert.That(comp.AppliedGenes.Contains(recipe.EnzymesPrototypeId), Is.False,
                $"{recipe.EnzymesPrototypeId} must not be applied while locked");

            // Even an explicit activation request is refused while the recipe
            // has not been unlocked by combining its ingredients.
            dna.SetGeneActive((body, comp), recipe, true);
            Assert.That(recipe.Active, Is.False,
                $"{recipe.EnzymesPrototypeId} must refuse activation before the recipe is unlocked");
            Assert.That(comp.AppliedGenes.Contains(recipe.EnzymesPrototypeId), Is.False,
                $"{recipe.EnzymesPrototypeId} must not be applied by a refused activation");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SequencingLocksRecipeGapsButKeepsOrdinaryGapsEditable()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var sequencing = server.System<DnaModifierConsoleSystem>();
        var containers = server.System<SharedContainerSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();

        EntityUid console = default;
        EntityUid subject = default;
        var recipeOrder = 0;
        var ordinaryOrder = 0;
        var recipeId = string.Empty;

        await server.WaitAssertion(() =>
        {
            dna.ClearDiscoveredGenes();
            var recipeIds = RecipeIds(prototypes);
            console = entMan.Spawn("DnaModifierConsole", map.MapCoords);
            entMan.GetComponent<ApcPowerReceiverComponent>(console).Powered = true;
            subject = SpawnScannedBody(console, entMan, containers,
                map.MapCoords.Offset(new Vector2(2f, 0f)));

            var comp = entMan.GetComponent<DnaModifierComponent>(subject);
            var recipe = RecipeGenes(comp, recipeIds).FirstOrDefault();
            var ordinary = comp.EnzymesPrototypes!.FirstOrDefault(g =>
                !recipeIds.Contains(g.EnzymesPrototypeId) && !g.Dormant &&
                g.EnzymesPrototypeId != StructuralEnzymesIndexerSystem.SpeciesGene);

            Assert.That(recipe, Is.Not.Null, "the subject needs a recipe block for this test");
            Assert.That(ordinary, Is.Not.Null, "the subject needs an ordinary block for this test");
            recipeOrder = recipe!.Order;
            ordinaryOrder = ordinary!.Order;
            recipeId = recipe.EnzymesPrototypeId;

            // The console opens the recipe block's sequencing view, but the
            // puzzle is read-only: its X gaps cannot be clicked.
            entMan.EventBus.RaiseLocalEvent(console, new GeneticSelectMessage(recipeOrder));
            var recipePuzzle = sequencing.GetPortablePuzzle(console, subject);
            Assert.That(recipePuzzle, Is.Not.Null,
                "a recipe block must still open its sequencing view");
            Assert.That(recipePuzzle!.ReadOnly, Is.True,
                "recipe X gaps must not be clickable");

            // A modified client could still forge a submit with a guessed answer.
            entMan.EventBus.RaiseLocalEvent(console,
                new GeneticSubmitMessage(recipePuzzle.Token, new string('A', GeneticSequence.StructuralPairs)));
            Assert.That(sequencing.GetPortablePuzzle(console, subject), Is.Null,
                "a forged recipe submit must be consumed without applying anything");
            Assert.That(sequencing.IsGeneDiscovered(recipeId), Is.False,
                "a forged recipe submit must not discover the gene");

            // Ordinary genes keep editable X gaps, so the lock is not too broad.
            entMan.EventBus.RaiseLocalEvent(console, new GeneticSelectMessage(ordinaryOrder));
            var ordinaryPuzzle = sequencing.GetPortablePuzzle(console, subject);
            Assert.That(ordinaryPuzzle, Is.Not.Null,
                "an ordinary block must still be sequenceable");
            Assert.That(ordinaryPuzzle!.ReadOnly, Is.False,
                "ordinary X gaps must remain clickable");

            // The handheld analyzer also shows the recipe view as read-only.
            sequencing.TrySelectPortableGene(console, subject, subject, recipeOrder);
            var portablePuzzle = sequencing.GetPortablePuzzle(console, subject);
            Assert.That(portablePuzzle, Is.Not.Null,
                "the portable analyzer must still open the recipe sequencing view");
            Assert.That(portablePuzzle!.ReadOnly, Is.True,
                "portable recipe X gaps must not be clickable");

            Assert.That(sequencing.TrySubmitPortableGene(console, subject, subject,
                    portablePuzzle.Token, new string('A', GeneticSequence.StructuralPairs)), Is.False,
                "the portable analyzer must refuse a forged recipe submit");
            Assert.That(sequencing.IsGeneDiscovered(recipeId), Is.False,
                "the portable analyzer must not discover a recipe gene");
        });

        await pair.CleanReturnAsync();
    }
}

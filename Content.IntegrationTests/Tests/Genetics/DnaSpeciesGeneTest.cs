// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Server.Genetics.System;
using Content.Server.Medical.Components;
using Content.Server.Power.Components;
using Content.Shared.DoAfter;
using Content.Shared.Genetics;
using Content.Shared.Genetics.Systems;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests.Genetics;

[TestFixture]
public sealed class DnaSpeciesGeneTest
{
    private static EnzymesPrototypeInfo Species(DnaModifierComponent comp)
        => comp.EnzymesPrototypes!.Single(g => g.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene);

    private static void StartInjection(IEntityManager entMan, SharedDoAfterSystem doAfter,
        EntityUid injector, EntityUid user, EntityUid target)
    {
        var args = new DoAfterArgs(entMan, user, TimeSpan.Zero, new DnaInjectorDoAfterEvent(), injector,
            target: target, used: injector)
        {
            // The test simulates the completed interaction directly.
            DistanceThreshold = null
        };
        Assert.That(doAfter.TryStartDoAfter(args), Is.True, "the injection do-after should start");
    }

    private static int CountPrototype(IEntityManager entMan, string prototypeId)
    {
        var count = 0;
        var query = entMan.EntityQueryEnumerator<MetaDataComponent>();
        while (query.MoveNext(out _, out var meta))
        {
            if (meta.EntityPrototype?.ID == prototypeId)
                count++;
        }

        return count;
    }

    private static EntityUid FindSingleInjector(IEntityManager entMan)
    {
        var query = entMan.EntityQueryEnumerator<DnaModifierInjectorComponent>();
        EntityUid found = default;
        var count = 0;
        while (query.MoveNext(out var uid, out var injector))
        {
            found = uid;
            count++;
            Assert.That(injector.TransferSpecies, Is.True,
                "the injector must be allowed to transfer the Species gene");
        }

        Assert.That(count, Is.EqualTo(1), "the console must create exactly one injector per press");
        return found;
    }

    [Test]
    public async Task SpawnedFormsHaveCorrectSpeciesGeneAndToggleSwaps()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var map = await pair.CreateTestMap();

        EntityUid human = default;
        EntityUid reptilian = default;
        EntityUid monkey = default;
        EntityUid variant = default;

        await server.WaitAssertion(() =>
        {
            human = entMan.Spawn("MobHuman", map.MapCoords);
            reptilian = entMan.Spawn("MobReptilian", map.MapCoords);
            monkey = entMan.Spawn("MobMonkey", map.MapCoords);
            variant = entMan.Spawn("MobHumanSyndicateAgent", map.MapCoords);

            Assert.Multiple(() =>
            {
                Assert.That(Species(entMan.GetComponent<DnaModifierComponent>(human)).Active, Is.True,
                    "a spawned human must have the species gene active");
                Assert.That(Species(entMan.GetComponent<DnaModifierComponent>(reptilian)).Active, Is.True,
                    "a spawned reptilian must have the species gene active");
                Assert.That(Species(entMan.GetComponent<DnaModifierComponent>(monkey)).Active, Is.False,
                    "a spawned monkey is an animal and must have the species gene inactive");
                Assert.That(Species(entMan.GetComponent<DnaModifierComponent>(variant)).Active, Is.True,
                    "a humanoid job variant must still have the species gene active");
            });
        });

        EntityUid animal = default;
        await server.WaitAssertion(() =>
        {
            var comp = entMan.GetComponent<DnaModifierComponent>(human);
            dna.SetGeneActive((human, comp), Species(comp), false);

            Assert.That(entMan.GetComponent<MetaDataComponent>(human).EntityPaused, Is.True,
                "the humanoid form should be stored paused after turning the gene off");

            var query = entMan.EntityQueryEnumerator<DnaLowestComponent>();
            while (query.MoveNext(out var uid, out var lowest))
            {
                if (lowest.Parent == human)
                {
                    animal = uid;
                    break;
                }
            }

            Assert.That(animal, Is.Not.EqualTo(default(EntityUid)),
                "disabling species must spawn the animal form");
            Assert.That(entMan.GetComponent<MetaDataComponent>(animal).EntityPrototype?.ID,
                Is.EqualTo("MobMonkey"));
            Assert.That(Species(entMan.GetComponent<DnaModifierComponent>(animal)).Active, Is.False,
                "the spawned animal must have the species gene inactive");
        });

        await server.WaitAssertion(() =>
        {
            var animalComp = entMan.GetComponent<DnaModifierComponent>(animal);
            dna.SetGeneActive((animal, animalComp), Species(animalComp), true);

            Assert.Multiple(() =>
            {
                Assert.That(entMan.EntityExists(animal), Is.False,
                    "the animal form should be consumed when restoring the humanoid");
                Assert.That(entMan.EntityExists(human), Is.True);
                Assert.That(entMan.GetComponent<MetaDataComponent>(human).EntityPaused, Is.False,
                    "the restored humanoid must be unpaused");
                Assert.That(Species(entMan.GetComponent<DnaModifierComponent>(human)).Active, Is.True,
                    "the restored humanoid must have the species gene active");
            });
        });

        // Feroxi's lower form (space goldfish) has no HumanoidAppearance, so it
        // exercises the path where the lower form gets a fresh DnaModifier.
        EntityUid feroxi = default;
        EntityUid fish = default;
        await server.WaitAssertion(() =>
        {
            feroxi = entMan.Spawn("MobFeroxi", map.MapCoords);
            var comp = entMan.GetComponent<DnaModifierComponent>(feroxi);
            Assert.That(Species(comp).Active, Is.True, "a spawned feroxi must have the species gene active");

            dna.SetGeneActive((feroxi, comp), Species(comp), false);

            var query = entMan.EntityQueryEnumerator<DnaLowestComponent>();
            while (query.MoveNext(out var uid, out var lowest))
            {
                if (lowest.Parent == feroxi)
                {
                    fish = uid;
                    break;
                }
            }

            Assert.That(fish, Is.Not.EqualTo(default(EntityUid)),
                "disabling species must spawn the feroxi animal form");
            Assert.That(entMan.GetComponent<MetaDataComponent>(fish).EntityPrototype?.ID,
                Is.EqualTo("MobCarpGoldfish"));
            Assert.That(Species(entMan.GetComponent<DnaModifierComponent>(fish)).Active, Is.False);
        });

        await server.WaitAssertion(() =>
        {
            var fishComp = entMan.GetComponent<DnaModifierComponent>(fish);
            dna.SetGeneActive((fish, fishComp), Species(fishComp), true);

            Assert.Multiple(() =>
            {
                Assert.That(entMan.EntityExists(fish), Is.False);
                Assert.That(entMan.EntityExists(feroxi), Is.True);
                Assert.That(Species(entMan.GetComponent<DnaModifierComponent>(feroxi)).Active, Is.True);
            });
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task FullSampleInjectorPromotesAnimalToHumanoid()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var dnaClient = server.System<DnaClientSystem>();
        var doAfter = server.System<SharedDoAfterSystem>();
        var map = await pair.CreateTestMap();

        EntityUid fullSampleInjector = default;
        EntityUid promotedMonkey = default;
        EntityUid untouchedMonkey = default;
        var humansBefore = 0;

        await server.WaitAssertion(() =>
        {
            var donor = entMan.Spawn("MobHuman", map.MapCoords.Offset(new Vector2(-2f, 0f)));
            var donorProfile = dna.CreateGeneticSample(donor);
            Assert.That(donorProfile?.Info, Is.Not.Null,
                "the human donor must expose its structural enzymes");
            Assert.That(donorProfile!.Info!.Any(g =>
                    g.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene && g.Active), Is.True,
                "the human donor must carry an active Species block");

            var console = entMan.Spawn("DnaModifierConsole", map.MapCoords);
            var consoleComp = entMan.GetComponent<DnaModifierConsoleComponent>(console);
            var client = entMan.GetComponent<DnaClientComponent>(console);
            consoleComp.GeneticScanner = donor;
            consoleComp.LastInjectorTime = server.ResolveDependency<IGameTiming>().CurTime - consoleComp.InjectorCooldown;
            entMan.GetComponent<ApcPowerReceiverComponent>(console).Powered = true;
            Assert.That(dnaClient.TryAddToBuffer((console, client), 1, donorProfile), Is.True,
                "the saved sample should be placed in the console buffer");

            // This is the same path used by the "Injector" button on an
            // EU+EE/EE buffer.
            entMan.EventBus.RaiseLocalEvent(console,
                new DnaModifierConsoleInjectorEvent(entMan.GetNetEntity(console), 1));

            fullSampleInjector = FindSingleInjector(entMan);

            promotedMonkey = entMan.Spawn("MobMonkey", map.MapCoords.Offset(new Vector2(2f, 0f)));
            StartInjection(entMan, doAfter, fullSampleInjector, donor, promotedMonkey);

            // A block/common-gene injector must still leave the animal alone.
            untouchedMonkey = entMan.Spawn("MobMonkey", map.MapCoords.Offset(new Vector2(4f, 0f)));
            var commonGeneInjector = entMan.Spawn("DnaInjector", map.MapCoords.Offset(new Vector2(0f, 2f)));
            dna.OnFillingInjector(commonGeneInjector, null, new List<EnzymesPrototypeInfo>
            {
                new()
                {
                    EnzymesPrototypeId = "GeneticsStrongMinor",
                    Active = true
                }
            });
            StartInjection(entMan, doAfter, commonGeneInjector, donor, untouchedMonkey);

            humansBefore = CountPrototype(entMan, "MobHuman");
        });

        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.EntityExists(promotedMonkey), Is.False,
                "the injected animal must be replaced by its humanoid form");
            Assert.That(CountPrototype(entMan, "MobHuman"), Is.EqualTo(humansBefore + 1),
                "the full sample injector must promote the animal to MobHuman");

            Assert.That(entMan.EntityExists(untouchedMonkey), Is.True,
                "a common gene injector must not transform the animal");
            Assert.That(entMan.GetComponent<MetaDataComponent>(untouchedMonkey).EntityPrototype?.ID,
                Is.EqualTo("MobMonkey"));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task BlockInjectorSwapsSpeciesFormsBothWays()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var dnaClient = server.System<DnaClientSystem>();
        var doAfter = server.System<SharedDoAfterSystem>();
        var map = await pair.CreateTestMap();

        EntityUid humanDonor = default;
        EntityUid monkeyDonor = default;
        EntityUid console = default;
        EntityUid blockInjector = default;
        EntityUid promotedMonkey = default;
        EntityUid demotedHuman = default;
        var humansBefore = 0;
        var monkeysBefore = 0;
        var speciesOrder = 0;

        await server.WaitAssertion(() =>
        {
            humanDonor = entMan.Spawn("MobHuman", map.MapCoords.Offset(new Vector2(-4f, 0f)));
            monkeyDonor = entMan.Spawn("MobMonkey", map.MapCoords.Offset(new Vector2(-2f, 0f)));

            var humanProfile = dna.CreateGeneticSample(humanDonor);
            var monkeyProfile = dna.CreateGeneticSample(monkeyDonor);
            Assert.That(humanProfile?.Info, Is.Not.Null);
            Assert.That(monkeyProfile?.Info, Is.Not.Null);

            var humanSpecies = humanProfile!.Info!.Single(g => g.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene);
            var monkeySpecies = monkeyProfile!.Info!.Single(g => g.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene);
            Assert.Multiple(() =>
            {
                Assert.That(humanSpecies.Active, Is.True, "the human donor's Species block is active");
                Assert.That(monkeySpecies.Active, Is.False, "the monkey donor's Species block is inactive");
            });
            speciesOrder = humanSpecies.Order;

            console = entMan.Spawn("DnaModifierConsole", map.MapCoords);
            var consoleComp = entMan.GetComponent<DnaModifierConsoleComponent>(console);
            var client = entMan.GetComponent<DnaClientComponent>(console);
            consoleComp.GeneticScanner = humanDonor;
            consoleComp.LastInjectorTime = server.ResolveDependency<IGameTiming>().CurTime - consoleComp.InjectorCooldown;
            entMan.GetComponent<ApcPowerReceiverComponent>(console).Powered = true;
            Assert.That(dnaClient.TryAddToBuffer((console, client), 1, humanProfile), Is.True);
            Assert.That(dnaClient.TryAddToBuffer((console, client), 2, monkeyProfile), Is.True);

            // Species block from an active (humanoid) donor promotes an animal.
            entMan.EventBus.RaiseLocalEvent(console,
                new DnaModifierInjectBlockEvent(entMan.GetNetEntity(console), 1, speciesOrder));
            blockInjector = FindSingleInjector(entMan);
            promotedMonkey = entMan.Spawn("MobMonkey", map.MapCoords.Offset(new Vector2(2f, 0f)));
            StartInjection(entMan, doAfter, blockInjector, humanDonor, promotedMonkey);
            humansBefore = CountPrototype(entMan, "MobHuman");
        });

        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.EntityExists(promotedMonkey), Is.False,
                "the promoted animal must be replaced by its humanoid form");
            Assert.That(CountPrototype(entMan, "MobHuman"), Is.EqualTo(humansBefore + 1),
                "an active Species block must promote the animal to MobHuman");

            // Species block from an inactive (animal) donor demotes a humanoid.
            var consoleComp = entMan.GetComponent<DnaModifierConsoleComponent>(console);
            consoleComp.LastInjectorTime = server.ResolveDependency<IGameTiming>().CurTime - consoleComp.InjectorCooldown;
            entMan.GetComponent<ApcPowerReceiverComponent>(console).Powered = true;
            entMan.EventBus.RaiseLocalEvent(console,
                new DnaModifierInjectBlockEvent(entMan.GetNetEntity(console), 2, speciesOrder));
            blockInjector = FindSingleInjector(entMan);

            demotedHuman = entMan.Spawn("MobHuman", map.MapCoords.Offset(new Vector2(4f, 0f)));
            StartInjection(entMan, doAfter, blockInjector, humanDonor, demotedHuman);

            monkeysBefore = CountPrototype(entMan, "MobMonkey");
        });

        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(CountPrototype(entMan, "MobMonkey"), Is.EqualTo(monkeysBefore + 1),
                "an inactive Species block must demote the humanoid to its animal form");
            Assert.That(entMan.GetComponent<MetaDataComponent>(demotedHuman).EntityPaused, Is.True,
                "the demoted humanoid form must be stored paused");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task WholeSampleDemotesHumanoidToAnimalBothPaths()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var dnaClient = server.System<DnaClientSystem>();
        var doAfter = server.System<SharedDoAfterSystem>();
        var containers = server.System<SharedContainerSystem>();
        var map = await pair.CreateTestMap();

        EntityUid console = default;
        EntityUid monkeyDonor = default;
        EntityUid injectorTarget = default;
        EntityUid scanner = default;
        EntityUid subjectTarget = default;
        var monkeysBeforeSubject = 0;

        await server.WaitAssertion(() =>
        {
            monkeyDonor = entMan.Spawn("MobMonkey", map.MapCoords.Offset(new Vector2(-3f, 0f)));
            var monkeyProfile = dna.CreateGeneticSample(monkeyDonor);
            Assert.That(monkeyProfile?.Info, Is.Not.Null);
            var species = monkeyProfile!.Info!.Single(g =>
                g.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene);
            Assert.That(species.Active, Is.False, "the monkey donor's Species block is inactive");

            console = entMan.Spawn("DnaModifierConsole", map.MapCoords);
            var consoleComp = entMan.GetComponent<DnaModifierConsoleComponent>(console);
            var client = entMan.GetComponent<DnaClientComponent>(console);
            consoleComp.GeneticScanner = monkeyDonor;
            consoleComp.LastInjectorTime = server.ResolveDependency<IGameTiming>().CurTime - consoleComp.InjectorCooldown;
            entMan.GetComponent<ApcPowerReceiverComponent>(console).Powered = true;
            Assert.That(dnaClient.TryAddToBuffer((console, client), 1, monkeyProfile), Is.True);

            // The "Injector" button must carry the animal form as well.
            entMan.EventBus.RaiseLocalEvent(console,
                new DnaModifierConsoleInjectorEvent(entMan.GetNetEntity(console), 1));

            var injector = FindSingleInjector(entMan);
            injectorTarget = entMan.Spawn("MobOni", map.MapCoords.Offset(new Vector2(2f, 0f)));
            StartInjection(entMan, doAfter, injector, monkeyDonor, injectorTarget);
        });

        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<MetaDataComponent>(injectorTarget).EntityPaused, Is.True,
                "the injector item must demote the Oni");
            Assert.That(CountPrototype(entMan, "MobMonkeyOni"), Is.EqualTo(1),
                "the Oni must become its primitive form through the injector item");

            // The "inject into subject" button uses the same whole sample.
            var consoleComp = entMan.GetComponent<DnaModifierConsoleComponent>(console);
            scanner = entMan.Spawn("MedicalScanner", map.MapCoords.Offset(new Vector2(1f, 0f)));
            consoleComp.GeneticScanner = scanner;
            consoleComp.LastSubjectInjectTime = server.ResolveDependency<IGameTiming>().CurTime - consoleComp.SubjectInjectCooldown;
            entMan.GetComponent<ApcPowerReceiverComponent>(console).Powered = true;

            subjectTarget = entMan.Spawn("MobOni", map.MapCoords.Offset(new Vector2(3f, 0f)));
            var scannerComp = entMan.GetComponent<MedicalScannerComponent>(scanner);
            Assert.That(containers.Insert(subjectTarget, scannerComp.BodyContainer), Is.True,
                "the test subject must be placed inside the scanner");

            monkeysBeforeSubject = CountPrototype(entMan, "MobMonkeyOni");
            entMan.EventBus.RaiseLocalEvent(console,
                new DnaModifierConsoleSubjectInjectEvent(entMan.GetNetEntity(console), 1));
        });

        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<MetaDataComponent>(subjectTarget).EntityPaused, Is.True,
                "the subject button must demote the Oni");
            Assert.That(CountPrototype(entMan, "MobMonkeyOni"), Is.EqualTo(monkeysBeforeSubject + 1),
                "the Oni must become its primitive form through the subject button");
        });

        await pair.CleanReturnAsync();
    }
}

// SPDX-License-Identifier: AGPL-3.0-or-later
#nullable enable
using System.Linq;
using Content.Goobstation.Shared.Traits.Components;
using Content.Server.Genetics.System;
using Content.Server.Traits;
using Content.Shared.Buckle.Components;
using Content.Shared.Eye.Blinding.Components;
using Content.Shared.Genetics;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Movement.Components;
using Content.Shared.Preferences;
using Content.Shared.Speech.Muting;
using Content.Shared.Traits;
using Content.Shared.Traits.Assorted;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Genetics;

[TestFixture]
public sealed class DnaTraitGeneTest
{
    // Every disability trait that has a genetic counterpart must activate the
    // matching gene. The order matters only for readability: the trait profile
    // uses a set, so each test carries a single trait.
    private static readonly (string Trait, string Gene)[] TraitGenes =
    {
        ("Blindness", "MutationBlindness"),
        ("PoorVision", "MutationNearSightedness"),
        ("Monochromacy", "GeneticsColourblindnessDisease"),
        ("Muted", "MutationMute"),
        ("PainNumbness", "GeneticsCongenitalAnalgesiaBasic"),
        ("WheelchairBound", "GeneticsParalyzedDisease"),
        ("MovementImpaired", "GeneticsLimpDisease"),
        ("DeafTrait", "MutationDeafness"),
    };

    [Test]
    public async Task TraitDisabilitiesActivateTheirGenesAndDiscountInstability()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var traits = server.System<TraitSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            dna.ClearDiscoveredGenes();

            foreach (var (traitId, geneId) in TraitGenes)
            {
                var body = entMan.Spawn("MobHuman", map.MapCoords);
                var comp = entMan.GetComponent<DnaModifierComponent>(body);

                // Start with a positive-cost gene so the trait must actually
                // discount the total instead of merely keeping it at zero.
                var positive = comp.EnzymesPrototypes!.Single(g => g.EnzymesPrototypeId == "MutationGlowy");
                dna.SetGeneActive((body, comp), positive, true);
                var before = comp.Instability;
                Assert.That(before, Is.EqualTo(prototypes.Index<StructuralEnzymesPrototype>("MutationGlowy").CostInstability),
                    "the control gene must establish a positive instability baseline");

                var profile = HumanoidCharacterProfile.DefaultWithSpecies("Human")
                    .WithTraitPreference(traitId, prototypes);
                Assert.That(profile.TraitPreferences.Contains(traitId), Is.True,
                    $"{traitId} must be selectable in the character editor");
                traits.ApplyTraits(body, profile);

                var gene = comp.EnzymesPrototypes!.SingleOrDefault(g => g.EnzymesPrototypeId == geneId);
                Assert.That(gene, Is.Not.Null, $"{traitId} must still expose the {geneId} gene");
                Assert.That(gene!.Active, Is.True,
                    $"{traitId} must activate the {geneId} gene");
                // This is the same check the DNA console uses to render the
                // active toggle in the EE tab.
                Assert.That(dna.IsGeneActive((body, comp), gene), Is.True,
                    $"{geneId} must be shown as active in the DNA console");
                Assert.That(comp.AppliedGenes.Contains(geneId), Is.True,
                    $"{geneId} must be counted as an applied gene");

                var cost = prototypes.Index<StructuralEnzymesPrototype>(geneId).CostInstability;
                Assert.That(cost, Is.LessThan(0),
                    $"{geneId} must have a negative instability cost to grant a discount");
                Assert.That(comp.Instability, Is.EqualTo(before + cost),
                    $"{traitId} must apply the {geneId} instability discount");
            }
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task DisablingTraitGeneCuresTraitDisability()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var traits = server.System<TraitSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            dna.ClearDiscoveredGenes();
            var body = entMan.Spawn("MobHuman", map.MapCoords);
            var comp = entMan.GetComponent<DnaModifierComponent>(body);
            var profile = HumanoidCharacterProfile.DefaultWithSpecies("Human")
                .WithTraitPreference("Blindness", prototypes);
            traits.ApplyTraits(body, profile);

            var gene = comp.EnzymesPrototypes!.Single(g => g.EnzymesPrototypeId == "MutationBlindness");
            Assert.That(dna.IsGeneActive((body, comp), gene), Is.True);
            Assert.That(entMan.HasComponent<PermanentBlindnessComponent>(body), Is.True,
                "the trait must apply its own disability component");

            dna.SetGeneActive((body, comp), gene, false);

            Assert.That(gene.Active, Is.False, "the gene toggle must turn the gene off");
            Assert.That(comp.Instability, Is.EqualTo(0), "turning the gene off removes its discount");
            Assert.That(dna.IsGeneActive((body, comp), gene), Is.False,
                "the gene must disappear from the active gene list");
            Assert.That(entMan.HasComponent<PermanentBlindnessComponent>(body), Is.False,
                "turning the gene off must cure the disability granted by the trait");

            var blindable = entMan.GetComponent<BlindableComponent>(body);
            Assert.That(blindable.MinDamage, Is.EqualTo(0), "the blindness floor must be reset");
            Assert.That(blindable.EyeDamage, Is.EqualTo(0), "the eye damage must be reset");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task TraitGeneClaimsTheTraitComponents()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var traits = server.System<TraitSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var body = entMan.Spawn("MobHuman", map.MapCoords);
            var profile = HumanoidCharacterProfile.DefaultWithSpecies("Human")
                .WithTraitPreference("Muted", prototypes);
            traits.ApplyTraits(body, profile);

            Assert.That(entMan.HasComponent<MutedComponent>(body), Is.True,
                "the Muted trait must still add its component");
            var comp = entMan.GetComponent<DnaModifierComponent>(body);
            var gene = comp.EnzymesPrototypes!.Single(g => g.EnzymesPrototypeId == "MutationMute");
            Assert.That(gene.Active, Is.True);
            Assert.That(comp.GeneComponents[gene.EnzymesPrototypeId], Does.Contain(typeof(MutedComponent)),
                "the gene must own the component already added by the trait so it can be removed later");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task PureEnzymeInjectionCuresTraitDisabilities()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var dna = server.System<DnaModifierSystem>();
        var traits = server.System<TraitSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            dna.ClearDiscoveredGenes();

            foreach (var (traitId, geneId) in TraitGenes)
            {
                var body = entMan.Spawn("MobHuman", map.MapCoords);
                var comp = entMan.GetComponent<DnaModifierComponent>(body);
                var profile = HumanoidCharacterProfile.DefaultWithSpecies("Human")
                    .WithTraitPreference(traitId, prototypes);
                traits.ApplyTraits(body, profile);

                var trait = prototypes.Index<TraitPrototype>(traitId);
                var gene = comp.EnzymesPrototypes!.Single(g => g.EnzymesPrototypeId == geneId);

                foreach (var entry in trait.Components)
                {
                    var type = entry.Value.Component.GetType();
                    Assert.That(entMan.HasComponent(body, type), Is.True,
                        $"{traitId} must apply {type.Name}");
                }

                if (traitId == "MovementImpaired")
                {
                    // The trait hands the character a cane, and holding it is a
                    // full movement correction. Drop it to observe the limp.
                    var hands = server.System<SharedHandsSystem>();
                    Assert.That(hands.TryDrop(body), Is.True,
                        "the MovementImpaired trait must hand the character a cane");

                    var move = entMan.GetComponent<MovementSpeedModifierComponent>(body);
                    Assert.That(move.WalkSpeedModifier, Is.LessThan(1f),
                        "the MovementImpaired trait must slow the character down");
                }

                // Pure EE injection: every non-species gene is turned off.
                dna.ClearAppliedGenes((body, comp));

                Assert.That(dna.IsGeneActive((body, comp), gene), Is.False,
                    $"{geneId} must be inactive after pure EE injection");
                Assert.That(comp.Instability, Is.EqualTo(0),
                    $"{geneId} must stop discounting instability after pure EE injection");

                if (traitId == "WheelchairBound" &&
                    entMan.TryGetComponent<BuckleComponent>(body, out var buckle))
                {
                    Assert.That(buckle.BuckledTo, Is.Null,
                        "the wheelchair trait must release the player when the gene is cleared");
                }

                if (traitId == "MovementImpaired")
                {
                    var move = entMan.GetComponent<MovementSpeedModifierComponent>(body);
                    Assert.That(move.WalkSpeedModifier, Is.EqualTo(1f).Within(0.001f),
                        "the cure must restore the character's walking speed");
                    Assert.That(move.SprintSpeedModifier, Is.EqualTo(1f).Within(0.001f),
                        "the cure must restore the character's sprint speed");
                }

                foreach (var entry in trait.Components)
                {
                    var type = entry.Value.Component.GetType();
                    Assert.That(entMan.HasComponent(body, type), Is.False,
                        $"{traitId} must be cured by pure EE injection, but {type.Name} remained");
                }

                var geneProto = prototypes.Index<StructuralEnzymesPrototype>(geneId);
                if (geneProto.AddComponent != null)
                {
                    foreach (var entry in geneProto.AddComponent)
                    {
                        var type = entry.Value.Component.GetType();
                        Assert.That(entMan.HasComponent(body, type), Is.False,
                            $"{geneId} must remove {type.Name} when the gene is turned off");
                    }
                }

                // Re-enabling the gene must bring the trait disease back.
                dna.SetGeneActive((body, comp), gene, true);

                foreach (var entry in trait.Components)
                {
                    var type = entry.Value.Component.GetType();
                    Assert.That(entMan.HasComponent(body, type), Is.True,
                        $"{traitId} must return when {geneId} is re-enabled");
                }

                if (traitId == "MovementImpaired")
                {
                    var move = entMan.GetComponent<MovementSpeedModifierComponent>(body);
                    Assert.That(move.WalkSpeedModifier, Is.EqualTo(0.6f).Within(0.001f),
                        "re-enabling the gene must bring the limp back");
                }
            }
        });

        await pair.CleanReturnAsync();
    }
}

// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Linq;
using Content.Shared.Genetics;
using Content.Shared.Genetics.Systems;

namespace Content.Server.Genetics.System;

public sealed partial class DnaModifierSystem
{
    public void ClearAppliedGenes(Entity<DnaModifierComponent> subject)
    {
        if (subject.Comp.EnzymesPrototypes == null)
            return;

        foreach (var gene in subject.Comp.EnzymesPrototypes)
        {
            if (gene.EnzymesPrototypeId != StructuralEnzymesIndexerSystem.SpeciesGene)
                gene.Active = false;
        }

        TryChangeStructuralEnzymes(subject);
        Dirty(subject);
    }

    public int ActivateAllGenes(Entity<DnaModifierComponent> subject)
    {
        if (subject.Comp.EnzymesPrototypes == null)
            return 0;

        var activated = 0;
        foreach (var gene in subject.Comp.EnzymesPrototypes)
        {
            // Recipe results are intentionally excluded from the test action.
            // They must only become active through the combine operation.
            // Dormant genes must wake up through their own trigger.
            if (gene.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene ||
                IsRecipeResult(gene.EnzymesPrototypeId) || gene.Active || gene.Dormant)
                continue;

            gene.Active = true;
            activated++;
        }

        TryChangeStructuralEnzymes(subject);
        Dirty(subject);
        return activated;
    }

    public bool IsGeneActive(Entity<DnaModifierComponent> subject, EnzymesPrototypeInfo gene)
    {
        if (gene.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene)
            return gene.Active;
        if (subject.Comp.IntrinsicGenes.Contains(gene.EnzymesPrototypeId))
            return gene.Active && subject.Comp.GeneComponents.ContainsKey(gene.EnzymesPrototypeId);
        // Keep the UI synchronized with both the requested state and the
        // components actually applied to the entity.
        return gene.Active && subject.Comp.AppliedGenes.Contains(gene.EnzymesPrototypeId);

    }

    private HashSet<string>? _recipeResults;
    private bool IsRecipeResult(string id) => (_recipeResults ??= _prototype
        .EnumeratePrototypes<GeneticRecipePrototype>().Select(r => r.Result).ToHashSet()).Contains(id);

    public void SetGeneActive(Entity<DnaModifierComponent> subject, EnzymesPrototypeInfo gene, bool active,
        bool removeReplaced = true)
    {
        // Dormant genes cannot be toggled manually; only their trigger can
        // wake them up.
        if (gene.Dormant)
            return;

        if (active && _prototype.TryIndex<StructuralEnzymesPrototype>(gene.EnzymesPrototypeId, out var prototype))
        {
            var genes = subject.Comp.EnzymesPrototypes!;
            if (genes.Any(g => prototype.Conflicts.Contains(g.EnzymesPrototypeId) && IsGeneActive(subject, g)) ||
                prototype.Required.Any(id => !genes.Any(g => g.EnzymesPrototypeId == id && IsGeneActive(subject, g))))
                return;
            if (removeReplaced)
            {
                foreach (var removed in genes.Where(g => prototype.Removes.Contains(g.EnzymesPrototypeId)))
                    removed.Active = false;
            }
        }
        gene.Active = active;

        // Toggling the species gene is an explicit request to swap forms. The
        // generic structural refresh only restores animals it created itself,
        // so a natural humanoid turning Species off would otherwise stay in its
        // humanoid body with the gene marked inactive.
        if (gene.EnzymesPrototypeId == StructuralEnzymesIndexerSystem.SpeciesGene)
        {
            TryChangeLastBlock(subject.Owner, subject.Comp, gene);

            // The transition can delete the original entity (upgrade or a
            // restore of a previously created parent). Never touch it after it
            // has been replaced.
            if (TerminatingOrDeleted(subject.Owner))
                return;
        }

        TryChangeStructuralEnzymes(subject);
        Dirty(subject);
    }
}

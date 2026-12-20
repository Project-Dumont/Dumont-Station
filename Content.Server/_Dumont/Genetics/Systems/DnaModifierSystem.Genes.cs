// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Linq;
using Content.Shared.Genetics;
using Content.Shared.Genetics.Systems;
using Content.Shared.Traits;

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
        // A recipe result is never active until the combine tab unlocks it,
        // even if a stale sample or prototype carried the flag as true.
        if (IsRecipeResult(gene.EnzymesPrototypeId) && !IsGeneDiscovered(gene.EnzymesPrototypeId))
            return false;
        if (subject.Comp.IntrinsicGenes.Contains(gene.EnzymesPrototypeId))
            return gene.Active && subject.Comp.GeneComponents.ContainsKey(gene.EnzymesPrototypeId);
        // Keep the UI synchronized with both the requested state and the
        // components actually applied to the entity.
        return gene.Active && subject.Comp.AppliedGenes.Contains(gene.EnzymesPrototypeId);
    }

    /// <summary>
    /// Activates the gene linked to a character trait's genetic deficiency.
    /// The trait system has already added the trait's own components, so the
    /// gene takes ownership of them: disabling the gene later removes the
    /// disability, just like disabling an ordinary gene removes its effect.
    /// The gene also becomes active in the DNA console and its
    /// <see cref="StructuralEnzymesPrototype.CostInstability"/> is counted.
    /// </summary>
    public void ActivateTraitGene(Entity<DnaModifierComponent> subject, string geneId, TraitPrototype trait)
    {
        if (subject.Comp.EnzymesPrototypes == null)
            return;

        var gene = subject.Comp.EnzymesPrototypes.FirstOrDefault(g => g.EnzymesPrototypeId == geneId);
        if (gene == null || gene.Dormant)
            return;

        // Trait genes are part of the character's biology, like intrinsic
        // genes, so keep them across cloning and form changes.
        subject.Comp.IntrinsicGenes.Add(geneId);
        gene.Active = true;
        TryChangeStructuralEnzymes(subject);

        // Conflicts can deactivate the gene during the refresh above. In that
        // case leave the trait's components alone and let the other gene win.
        if (!gene.Active)
        {
            Dirty(subject);
            return;
        }

        // The trait added these components before the gene existed, so the
        // normal "missing component" ownership pass did not claim them. Claim
        // them now: a pure enzyme injection (all genes inactive) will remove
        // them and visually cure the trait's disability.
        if (!subject.Comp.GeneComponents.TryGetValue(geneId, out var owned))
        {
            owned = new HashSet<Type>();
            subject.Comp.GeneComponents[geneId] = owned;
        }

        foreach (var entry in trait.Components)
            owned.Add(entry.Value.Component.GetType());

        subject.Comp.AppliedGenes.Add(geneId);
        Dirty(subject);
    }

    /// <summary>
    /// Finds the trait that declares the given gene as its genetic deficiency.
    /// Used when a trait gene is re-enabled so the trait's own components
    /// (which may differ from the gene's prototype components) come back too.
    /// </summary>
    private bool TryGetTraitGene(string geneId, out TraitPrototype trait)
    {
        foreach (var candidate in _prototype.EnumeratePrototypes<TraitPrototype>())
        {
            if (candidate.GeneticGene?.Id != geneId)
                continue;

            trait = candidate;
            return true;
        }

        trait = default!;
        return false;
    }

    private readonly HashSet<string> _discoveredGenes = new();

    // Resolve the recipe set fresh on every use. A cached set built before the
    // prototypes finish loading (or after a reload) would silently treat every
    // recipe result as an ordinary gene and let the test controls activate it.
    private bool IsRecipeResult(string id) => _prototype
        .EnumeratePrototypes<GeneticRecipePrototype>().Any(recipe => recipe.Result == id);

    /// <summary>Whether this gene was unlocked this round by sequencing or combining.</summary>
    public bool IsGeneDiscovered(string id) => _discoveredGenes.Contains(id);

    /// <summary>
    /// Records a solved sequencing puzzle. Recipe results are refused unless the
    /// caller is the combination tab: crafted genes must never be reachable
    /// through sequencing, the test controls or a malformed client message.
    /// </summary>
    public bool DiscoverGene(string id, bool allowRecipe = false)
        => (allowRecipe || !IsRecipeResult(id)) && _discoveredGenes.Add(id);

    public void ClearDiscoveredGenes() => _discoveredGenes.Clear();

    public void SetGeneActive(Entity<DnaModifierComponent> subject, EnzymesPrototypeInfo gene, bool active,
        bool removeReplaced = true)
    {
        // Dormant genes cannot be toggled manually; only their trigger can
        // wake them up. Crafted genes stay locked until the combination tab
        // unlocks them, whichever control asks for the activation.
        if (gene.Dormant ||
            active && IsRecipeResult(gene.EnzymesPrototypeId) && !IsGeneDiscovered(gene.EnzymesPrototypeId))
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

// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Linq;
using Robust.Shared.Prototypes;

namespace Content.Shared.Genetics;

/// <summary>
/// Read-only view of the genetic catalog grouped by didactic category.
/// Intended as the data source for the future guide book.
/// </summary>
public static class GeneticCatalog
{
    public sealed record CategoryGroup(
        GeneticCategoryPrototype Category,
        IReadOnlyList<StructuralEnzymesPrototype> Genes);

    /// <summary>
    /// Builds the catalog ordered by <see cref="GeneticCategoryPrototype.Order"/>,
    /// with the genes of each category ordered by name.
    /// </summary>
    /// <param name="prototypes">Prototype manager used to enumerate the genes.</param>
    /// <param name="includeRecipeResults">
    /// When false, genes that are the result of a combination recipe are left
    /// out (useful for a guide that only lists naturally sequencable genes).
    /// </param>
    public static List<CategoryGroup> Build(
        IPrototypeManager prototypes,
        bool includeRecipeResults = true)
    {
        var recipeResults = includeRecipeResults
            ? null
            : prototypes.EnumeratePrototypes<GeneticRecipePrototype>()
                .Select(recipe => recipe.Result)
                .ToHashSet(StringComparer.Ordinal);

        var groups = new List<CategoryGroup>();
        foreach (var category in prototypes.EnumeratePrototypes<GeneticCategoryPrototype>()
                     .OrderBy(category => category.Order)
                     .ThenBy(category => category.ID, StringComparer.Ordinal))
        {
            var genes = prototypes.EnumeratePrototypes<StructuralEnzymesPrototype>()
                .Where(gene => gene.Category == category.ID)
                .Where(gene => recipeResults == null || !recipeResults.Contains(gene.ID))
                .OrderBy(gene => gene.Name, StringComparer.Ordinal)
                .ToList();

            groups.Add(new CategoryGroup(category, genes));
        }

        return groups;
    }
}

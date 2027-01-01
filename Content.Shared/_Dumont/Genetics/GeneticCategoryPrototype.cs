// SPDX-License-Identifier: AGPL-3.0-or-later
using Robust.Shared.Prototypes;

namespace Content.Shared.Genetics;

/// <summary>
/// Didactic grouping of structural enzymes. The categories are not a gameplay
/// mechanic by themselves; they exist so the future guide book (and any other
/// catalog UI) can present genes in a stable, ordered way.
/// </summary>
[Prototype]
public sealed partial class GeneticCategoryPrototype : IPrototype
{
    /// <summary>Category used by harmful genes.</summary>
    public const string Disease = "Disease";

    /// <summary>Category used by physical aptitude genes.</summary>
    public const string Aptitude = "Aptidao";

    /// <summary>Category used by ability genes.</summary>
    public const string Ability = "Habilidade";

    /// <summary>Category used by power genes.</summary>
    public const string Power = "Poder";

    [IdDataField]
    public string ID { get; private set; } = string.Empty;

    /// <summary>Localization id of the category name.</summary>
    [DataField(required: true)]
    public string Name = string.Empty;

    /// <summary>Localization id of the didactic description.</summary>
    [DataField]
    public string Description = string.Empty;

    /// <summary>Order in the guide book, lower values first.</summary>
    [DataField]
    public int Order;

    /// <summary>Whether the genes in this category are harmful to the carrier.</summary>
    [DataField]
    public bool Harmful;
}

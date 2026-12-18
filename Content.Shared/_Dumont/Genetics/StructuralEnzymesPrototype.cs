using Content.Shared.Genetics.Systems;
using Content.Shared.Damage;
using Content.Goobstation.Maths.FixedPoint;
using System.Numerics;
using Robust.Shared.Prototypes;

namespace Content.Shared.Genetics;

[Prototype, Access(typeof(SharedDnaModifierSystem))]
public sealed partial class StructuralEnzymesPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; set; } = string.Empty;

    [DataField] public string Name = string.Empty;
    [DataField] public string Abbreviation = string.Empty;
    [DataField] public int Difficulty = 8;
    [DataField] public HashSet<string> Replaces = new();
    [DataField] public HashSet<string> Conflicts = new();
    [DataField] public HashSet<string> Required = new();
    [DataField] public HashSet<string> Removes = new();

    // Trauma's data-driven passive mutation values, applied through the existing DNA system.
    [DataField] public float MeleeMultiplier = 1f;
    // Flat melee damage applied AFTER the multipliers (e.g. Forte's +6),
    // only to the carrier's own unarmed attacks.
    [DataField] public FixedPoint2 FlatMeleeDamage = FixedPoint2.Zero;
    [DataField] public DamageModifierSet? DamageModifiers;
    // Added directly to MetabolizerComponent.UpdateIntervalMultiplier.
    // Positive values slow metabolism down; negative values speed it up.
    [DataField] public float MetabolismBonus;
    [DataField] public float StaminaBonus;
    [DataField] public float BloodRefreshMultiplier = 1f;
    [DataField] public float BleedMultiplier = 1f;
    [DataField] public Vector2 Scale = Vector2.One;
    [DataField] public float ColdOffset;
    [DataField] public float HeatOffset;
    [DataField] public float Shivering = 1f;
    [DataField] public float Sweating = 1f;
    [DataField] public float MetabolismHeat = 1f;
    [DataField] public float HeatRegulation = 1f;
    [DataField] public List<EntProtoId> Actions = new();

    [DataField("message")]
    public string Message { get; set; } = default!;

    [DataField("addComponent")]
    public ComponentRegistry? AddComponent { get; private set; } = default!;

    [DataField("costInstability")]
    public int CostInstability { get; set; } = 0;

    [DataField("chanceAssimilation")]
    public float ChanceAssimilation { get; set; } = 1.0f;

    /// <summary>
    /// Didactic category of this gene. The YAML field keeps the historical
    /// "typeDeviation" name, but now points at a <see cref="GeneticCategoryPrototype"/>.
    /// </summary>
    [DataField("typeDeviation"), ViewVariables(VVAccess.ReadOnly)]
    public ProtoId<GeneticCategoryPrototype> Category = GeneticCategoryPrototype.Disease;
}

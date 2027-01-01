using System.Linq;
using Robust.Shared.Serialization;

namespace Content.Shared.Genetics;

[Serializable, NetSerializable]
public sealed class EnzymeInfo
{
    public string SampleName { get; set; } = string.Empty;
    public UniqueIdentifiersData? Identifier { get; set; }
    public List<EnzymesPrototypeInfo>? Info { get; set; }

    public object Clone()
    {
        return new EnzymeInfo
        {
            SampleName = SampleName,
            Identifier = Identifier != null ? Identifier.Clone() : null,
            Info = Info?.Select(e => (EnzymesPrototypeInfo)e.Clone()).ToList()
        };
    }
}

/// <summary>
/// Condition that wakes up a dormant gene. Chosen randomly when the
/// "Genoma Defeituoso" trait grants a dormant beneficial gene.
/// </summary>
[Serializable, NetSerializable]
public enum DormantGeneTrigger : byte
{
    None = 0,
    Vacuum,
    Asphyxiation,
    Brute,
    Burn,
    Poison,
    Darkness,
    Cold,
    Heat,
}

[Serializable, NetSerializable]
public sealed class EnzymesPrototypeInfo
{
    public string EnzymesPrototypeId { get; set; } = string.Empty;
    public bool Active { get; set; }
    public int Order { get; set; } = default!;

    /// <summary>
    /// Dormant genes are present in the DNA but inactive until their trigger
    /// happens. While dormant they cost no instability and cannot be toggled.
    /// </summary>
    public bool Dormant { get; set; }

    public DormantGeneTrigger DormantTrigger { get; set; } = DormantGeneTrigger.None;

    public object Clone()
    {
        return new EnzymesPrototypeInfo
        {
            EnzymesPrototypeId = EnzymesPrototypeId,
            Active = Active,
            Order = Order,
            Dormant = Dormant,
            DormantTrigger = DormantTrigger
        };
    }
}


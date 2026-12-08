using Content.Shared._Starlight.Scent.Systems;
using Robust.Shared.GameStates;

namespace Content.Shared._Starlight.Scent.Components;

/// <summary>
/// Marks an entity as having a unique, personal scent, same as DnaComponent for DNA.
/// </summary>
[RegisterComponent, ComponentProtoName("ScentSource"), NetworkedComponent, AutoGenerateComponentState, Access(typeof(SharedScentSystem))]
public sealed partial class ScentComponent : Component
{
    /// <summary>
    /// This entity's unique scent signature. Null until MapInit assigns one.
    /// </summary>
    [DataField, AutoNetworkedField]
    public string? ScentId;

    /// <summary>
    /// Additional shared scents this entity can emit.
    /// These do not uniquely identify the entity.
    /// </summary>
    [DataField, AutoNetworkedField]
    public List<string> AdditionalScents = new();

    [DataField]
    public float MergeRadius = 1f;

    [DataField]
    public float EmitInterval = 1.5f;

    [DataField]
    public float EmitIntervalVariance = 0.3f;

    [DataField]
    public float MinEmitInterval = 0.1f;

    [DataField]
    public float MergeStrengthStep = 0.25f;

    [DataField]
    public TimeSpan NextEmitTime;

    [DataField]
    public float DecayTime = 30f;

    [DataField]
    public float MinDecayTime = 1f;

    [DataField]
    public EntityUid? LastMarkerEntity;

    /// <summary>
    /// Current tail of this entity's pollen marker chain.
    /// Used to avoid repeated spatial lookups when emitting pollen.
    /// </summary>
    [DataField]
    public EntityUid? LastPollenMarkerEntity;
}

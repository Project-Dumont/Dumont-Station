using Content.Shared._Starlight.Scent.Systems;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Starlight.Scent.Components;

/// <summary>
/// Grants an entity a toggleable scent-vision (Toggle Smelling) and the ability to lock onto a
/// single scent once identified via Smell Target. Give to whatever has a sensitive nose.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true), Access(typeof(SharedScentSystem))]
public sealed partial class SmellerComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool Sniffing;

    [DataField, AutoNetworkedField]
    public string? TrackedScentId;

    /// <summary>
    /// Status effect granted while a tracked scent is active; drives the tracking alert and
    /// clears itself after <see cref="TrackDuration"/>.
    /// </summary>
    [DataField]
    public EntProtoId TrackStatusEffect = "StatusEffectTrackingScent";

    /// <summary>
    /// How long SetTrackedScent lasts before ClearTrackedScent fires automatically.
    /// </summary>
    [DataField]
    public TimeSpan TrackDuration = TimeSpan.FromMinutes(5);

    [DataField("toggleAction")]
    public EntProtoId ToggleAction = "ActionToggleSniff";

    [DataField]
    public EntityUid? ToggleActionEntity;

    [DataField("sneezeAction")]
    public EntProtoId SneezeAction = "ActionSneeze";

    [DataField]
    public EntityUid? SneezeActionEntity;

    [DataField("sniffObjectAction")]
    public EntProtoId SniffObjectAction = "ActionSniffObject";

    [DataField]
    public EntityUid? SniffObjectActionEntity;

    [DataField]
    public EntityUid? SniffTarget;

    [DataField]
    public float SniffRange = 2f;

    [DataField]
    public TimeSpan SmokeLockout = TimeSpan.FromSeconds(10);

    [DataField]
    public SoundSpecifier SneezeSound =
        new SoundPathSpecifier("/Audio/_Starlight/Scent/dog_sneeze.ogg", AudioParams.Default.WithVolume(-4));

    [DataField]
    public SoundSpecifier SniffSound = new SoundPathSpecifier("/Audio/_Starlight/Scent/dog_sniff.ogg");

    [DataField]
    public TimeSpan SniffDelay = TimeSpan.FromSeconds(1.5);

    [DataField, AutoNetworkedField]
    public ScentPerception Perception = ScentPerception.Full;
}

public enum ScentPerception : byte
{
    Full,
    Partial,
}

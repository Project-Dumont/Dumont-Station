using System;
using Content.Shared._Starlight.Scent.Systems;
using Robust.Shared.GameStates;

namespace Content.Shared._Starlight.Scent.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true), Access(typeof(SharedScentSystem))]
public sealed partial class ScentMarkerComponent : Component
{
    [DataField, AutoNetworkedField]
    public string ScentId = string.Empty;

    [DataField, AutoNetworkedField]
    public TimeSpan ExpiresAt;

    [DataField, AutoNetworkedField]
    public float Strength;

    [DataField, AutoNetworkedField]
    public TimeSpan TotalDuration;

    [DataField, AutoNetworkedField]
    public EntityUid? ContainedIn;

    [DataField, AutoNetworkedField]
    public bool WasDead;

    [DataField, AutoNetworkedField]
    public bool WasCloaked;

    [DataField, AutoNetworkedField]
    public bool IsPollen;
}

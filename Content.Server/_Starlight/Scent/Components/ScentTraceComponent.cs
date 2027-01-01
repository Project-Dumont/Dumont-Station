using Content.Server._Starlight.Scent.Systems;

namespace Content.Server._Starlight.Scent.Components;

[RegisterComponent, Access(typeof(ScentSystem))]
public sealed partial class ScentTraceComponent : Component
{
    [DataField]
    public Dictionary<string, ScentTraceInfo> Scents = new();

    [DataField]
    public float CleanDistance = 1.5f;

    [DataField]
    public float TraceLifetime = 300f;

    [DataField]
    public float PartialFreshnessFraction = 0.4f;
}

[DataDefinition]
public partial struct ScentTraceInfo
{
    [DataField]
    public TimeSpan LastTouched;

    [DataField]
    public string? Species;
}

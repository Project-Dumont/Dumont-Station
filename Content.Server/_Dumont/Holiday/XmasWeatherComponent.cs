using Content.Shared.Atmos;

namespace Content.Server._Dumont.Holiday;

[RegisterComponent, Access(typeof(XmasWeatherSystem))]
public sealed partial class XmasWeatherComponent : Component
{
    [ViewVariables]
    public string? Current;

    [ViewVariables]
    public TimeSpan NextChange;

    /// <summary>
    /// Null when there is no blizzard
    /// </summary>
    [ViewVariables]
    public TimeSpan? StormEnd;

    /// <summary>
    /// Tiles the blizzard will still cover with snow.
    /// </summary>
    [ViewVariables]
    public List<(EntityUid Grid, Vector2i Pos)> SnowTiles = new();

    /// <summary>
    /// When to look for tiles again, as the station can get breached during the blizzard.
    /// </summary>
    [ViewVariables]
    public TimeSpan NextSnowRefresh;

    [ViewVariables]
    public TimeSpan NextSnow;

    /// <summary>
    /// Null until the first refresh
    /// </summary>
    [ViewVariables]
    public TimeSpan? SnowDelay;

    /// <summary>
    /// Air cooled by the blizzard and the temperature
    /// </summary>
    public List<(GasMixture Air, float Temperature)> ColdAir = new();

    [ViewVariables]
    public TimeSpan TemperatureEnd;

    [ViewVariables]
    public TimeSpan NextTemperature;
}

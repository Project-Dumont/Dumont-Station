using Content.Server.Atmos.EntitySystems;
using Content.Server.GameTicking;
using Content.Server.Holiday;
using Content.Server.Shuttles.Components;
using Content.Server.Station.Events;
using Content.Server.Station.Systems;
using Content.Shared.Atmos;
using Content.Shared.Station.Components;
using Content.Shared.Weather;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Dumont.Holiday;

public sealed partial class XmasWeatherSystem : EntitySystem
{
    [Dependency] private AtmosphereSystem _atmos = default!;
    [Dependency] private GameTicker _ticker = default!;
    [Dependency] private HolidaySystem _holiday = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private SharedWeatherSystem _weather = default!;
    [Dependency] private StationSystem _station = default!;

    // -12C
    private const float ColdTemperature = 261.15f;

    // anything hotter is a fire or an engine, those are left alone.
    private const float MaxCooledTemperature = 303.15f;

    private static readonly string[] CalmWeathers = ["SnowfallLight", "SnowfallMedium", "SnowfallLobster"];
    private static readonly ProtoId<WeatherPrototype> StormWeather = "SnowfallHeavy";

    private static readonly TimeSpan MinChange = TimeSpan.FromMinutes(8);
    private static readonly TimeSpan MaxChange = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan TemperatureDuration = TimeSpan.FromMinutes(2); // to cool down or warm up
    private static readonly TimeSpan TemperatureDelay = TimeSpan.FromSeconds(5);

    public override void Initialize()
    {
        SubscribeLocalEvent<StationPostInitEvent>(OnStationPostInit);
    }

    private void OnStationPostInit(ref StationPostInitEvent ev)
    {
        if (_holiday.IsCurrentlyHoliday("FestiveSeason") && HasComp<StationArrivalsComponent>(ev.Station))
            EnsureComp<XmasWeatherComponent>(ev.Station);
    }

    public override void Update(float frameTime)
    {
        if (_ticker.RunLevel != GameRunLevel.InRound)
            return;

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<XmasWeatherComponent, StationDataComponent>();
        while (query.MoveNext(out var uid, out var comp, out var data))
        {
            UpdateTemperature(comp, now);

            if (comp.StormEnd != null)
            {
                UpdateSnow((uid, comp, data), now);
                continue;
            }

            if (now < comp.NextChange)
                continue;

            comp.NextChange = now + _random.Next(MinChange, MaxChange);

            var options = new List<string>(CalmWeathers);
            if (comp.Current != null)
                options.Remove(comp.Current);

            comp.Current = _random.Pick(options);
            SetWeather((uid, data), comp.Current);
        }
    }

    private void SetWeather(Entity<StationDataComponent> station, ProtoId<WeatherPrototype> weather)
    {
        if (_station.GetLargestGrid((station, station.Comp)) is { } grid)
            _weather.SetWeather(Transform(grid).MapID, _proto.Index(weather), null);
    }

    public void StartStorm(Entity<StationDataComponent> station, TimeSpan duration)
    {
        var now = _timing.CurTime;
        var comp = EnsureComp<XmasWeatherComponent>(station);
        comp.StormEnd = now + duration;
        comp.Current = null;
        SetWeather(station, StormWeather);

        comp.NextSnowRefresh = now;
        comp.SnowDelay = null;

        comp.TemperatureEnd = now + TemperatureDuration;
        comp.NextTemperature = now;

        // Still warming up from the last one, the original temperatures are already saved
        if (comp.ColdAir.Count > 0)
            return;

        foreach (var grid in station.Comp.Grids)
        {
            foreach (var air in _atmos.GetAllMixtures(grid))
            {
                // Also skips freezers, which are already colder
                if (!air.Immutable && air.TotalMoles > 0 && air.Temperature is > ColdTemperature and < MaxCooledTemperature)
                    comp.ColdAir.Add((air, air.Temperature));
            }
        }
    }

    public void EndStorm(Entity<XmasWeatherComponent?> station)
    {
        if (!Resolve(station, ref station.Comp, false) || station.Comp.StormEnd == null)
            return;

        var now = _timing.CurTime;
        station.Comp.StormEnd = null;
        station.Comp.SnowTiles.Clear();
        station.Comp.NextChange = now;
        station.Comp.TemperatureEnd = now + TemperatureDuration;
        station.Comp.NextTemperature = now;
    }

    private void UpdateTemperature(XmasWeatherComponent comp, TimeSpan now)
    {
        if (comp.ColdAir.Count == 0 || now < comp.NextTemperature)
            return;

        if (now >= comp.TemperatureEnd)
        {
            // done warming up
            if (comp.StormEnd == null)
                comp.ColdAir.Clear();

            return;
        }

        comp.NextTemperature = now + TemperatureDelay;

        var step = (MaxCooledTemperature - ColdTemperature) * (float) (TemperatureDelay / TemperatureDuration) * 1.1f;
        foreach (var (air, original) in comp.ColdAir)
        {
            if (comp.StormEnd != null)
            {
                if (air.Temperature is > ColdTemperature and < MaxCooledTemperature)
                    air.Temperature = MathF.Max(ColdTemperature, air.Temperature - step);
            }
            else if (air.Temperature < original)
            {
                air.Temperature = MathF.Min(original, air.Temperature + step);
            }
        }
    }
}

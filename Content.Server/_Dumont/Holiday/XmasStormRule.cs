using Content.Server.Shuttles.Components;
using Content.Server.StationEvents.Components;
using Content.Server.StationEvents.Events;
using Content.Shared.GameTicking.Components;
using Content.Shared.Station.Components;

namespace Content.Server._Dumont.Holiday;

public sealed partial class XmasStormRule : StationEventSystem<XmasStormRuleComponent>
{
    [Dependency] private XmasWeatherSystem _xmasWeather = default!;

    protected override void Added(EntityUid uid, XmasStormRuleComponent comp, GameRuleComponent gameRule, GameRuleAddedEvent args)
    {
        base.Added(uid, comp, gameRule, args);

        var minutes = (gameRule.Delay?.Min ?? 0) / 60;
        var query = EntityQueryEnumerator<StationArrivalsComponent, StationDataComponent>();
        while (query.MoveNext(out var station, out _, out _))
        {
            ChatSystem.DispatchStationAnnouncement(station,
                Loc.GetString("xmas-weather-storm-warning", ("minutes", minutes)),
                colorOverride: Color.Cyan);
        }
    }

    protected override void Started(EntityUid uid, XmasStormRuleComponent comp, GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        base.Started(uid, comp, gameRule, args);

        if (!TryComp<StationEventComponent>(uid, out var stationEvent) || stationEvent.EndTime is not { } end)
            return;

        var query = EntityQueryEnumerator<StationArrivalsComponent, StationDataComponent>();
        while (query.MoveNext(out var station, out _, out var data))
        {
            _xmasWeather.StartStorm((station, data), end - Timing.CurTime);
        }
    }

    protected override void Ended(EntityUid uid, XmasStormRuleComponent comp, GameRuleComponent gameRule, GameRuleEndedEvent args)
    {
        base.Ended(uid, comp, gameRule, args);

        var query = EntityQueryEnumerator<XmasWeatherComponent>();
        while (query.MoveNext(out var station, out var weather))
        {
            _xmasWeather.EndStorm((station, weather));
        }
    }
}

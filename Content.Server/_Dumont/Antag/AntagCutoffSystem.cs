using Content.Goobstation.Common.StationEvents.SecretPlus;
using Content.Server.Antag.Components;
using Content.Server.GameTicking;
using Content.Server.StationEvents.Components;
using Content.Shared._Dumont.CCVar;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;

namespace Content.Server._Dumont.Antag;

/// <summary>
/// Stops new antags and hostile events after long round time.
/// </summary>
public sealed partial class AntagCutoffSystem : EntitySystem
{
    [Dependency] private GameTicker _ticker = default!;
    [Dependency] private IConfigurationManager _cfg = default!;

    private static readonly ProtoId<EventTypePrototype> HostileEvent = "HostilesSpawn";

    private int _cutoffMinutes;

    public bool Reached => _cutoffMinutes > 0
        && _ticker.RunLevel == GameRunLevel.InRound
        && _ticker.RoundDuration() >= TimeSpan.FromMinutes(_cutoffMinutes);

    public override void Initialize()
    {
        base.Initialize();

        Subs.CVar(_cfg, DumontCVars.AntagCutoffMinutes, value => _cutoffMinutes = value, true);
    }

    public bool IsBlocked(EntityPrototype proto, StationEventComponent stationEvent)
    {
        return Reached
            && (stationEvent.EventType == HostileEvent
                || proto.HasComp<AntagSelectionComponent>(EntityManager.ComponentFactory));
    }
}

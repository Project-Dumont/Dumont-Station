// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server._Dumont.AlertLevel;
using Content.Server.Communications;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Robust.Shared.Timing;

namespace Content.Server.AlertLevel;

public sealed partial class AlertLevelSystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private CommunicationsConsoleSystem _comms = default!;
    [Dependency] private SharedAirlockSystem _airlock = default!;

    private static readonly LocId SaaeSender = "saae-announcement-sender";

    /// <summary>
    /// How long the station has been on its current alert level, counted from when the level's sound started.
    /// Null while the sound is still queued.
    /// </summary>
    public TimeSpan? GetLevelElapsed(EntityUid station)
    {
        if (!TryComp<AlertLevelTimerComponent>(station, out var timer) || timer.StartTime is not { } start)
            return null;

        return _timing.CurTime - start;
    }

    /// <summary>
    /// Stops the current level from doing its emergency access and escape pods stuff.
    /// </summary>
    public void SkipLevelEvents(EntityUid station)
    {
        if (!TryComp<AlertLevelTimerComponent>(station, out var timer))
            return;

        timer.EmergencyAccessDone = true;
        timer.EscapePodsDone = true;
    }

    private void StopLevelSound(AlertLevelComponent alert)
    {
        if (alert.AlertLevels is not { } levels ||
            !levels.Levels.TryGetValue(alert.CurrentLevel, out var detail) ||
            !detail.StopSoundOnChange)
            return;

        _saae.Stop("alert");
    }

    private bool CanPlayLevelSound(EntityUid station, string level, AlertLevelDetail detail)
    {
        return !detail.PlaySoundOnce || EnsureComp<AlertLevelTimerComponent>(station).PlayedSounds.Add(level);
    }

    private void StartLevelTimer(EntityUid station, string level, bool waitForSound)
    {
        var timer = EnsureComp<AlertLevelTimerComponent>(station);
        ResetEmergencyAccess(timer);
        timer.Level = level;
        timer.StartTime = waitForSound ? null : _timing.CurTime;
        timer.EmergencyAccessDone = false;
        timer.EscapePodsDone = false;
    }

    private void OnLevelSoundStarted(EntityUid station, string level)
    {
        if (!TryComp<AlertLevelTimerComponent>(station, out var timer) || timer.Level != level || timer.StartTime != null)
            return;

        timer.StartTime = _timing.CurTime;
    }

    private void UpdateLevelTimers()
    {
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<AlertLevelTimerComponent, AlertLevelComponent>();
        while (query.MoveNext(out var station, out var timer, out var alert))
        {
            if (timer.StartTime is not { } start ||
                alert.AlertLevels is not { } levels ||
                !levels.Levels.TryGetValue(timer.Level, out var detail))
                continue;

            var elapsed = now - start;
            if (!timer.EmergencyAccessDone && detail.EmergencyAccessDelay is { } accessDelay && elapsed >= accessDelay)
            {
                timer.EmergencyAccessDone = true;
                SetEmergencyAccess((station, timer));
            }

            if (!timer.EscapePodsDone && detail.EscapePodsDelay is { } podsDelay && elapsed >= podsDelay)
            {
                timer.EscapePodsDone = true;
                UnlockEscapePods(station, detail);
            }
        }
    }

    private void SetEmergencyAccess(Entity<AlertLevelTimerComponent> station)
    {
        var query = EntityQueryEnumerator<AirlockComponent>();
        while (query.MoveNext(out var uid, out var airlock))
        {
            if (airlock.EmergencyAccess || _stationSystem.GetOwningStation(uid) != station.Owner)
                continue;

            _airlock.SetEmergencyAccess((uid, airlock), true);
            if (airlock.EmergencyAccess)
                station.Comp.Airlocks.Add(uid);
        }
    }

    private void ResetEmergencyAccess(AlertLevelTimerComponent timer)
    {
        foreach (var uid in timer.Airlocks)
        {
            if (TryComp<AirlockComponent>(uid, out var airlock))
                _airlock.SetEmergencyAccess((uid, airlock), false);
        }

        timer.Airlocks.Clear();
    }

    private void UnlockEscapePods(EntityUid station, AlertLevelDetail detail)
    {
        if (_comms.EscapePodsUnlocked)
            return;

        _comms.SetEscapePodsLocked(false);
        _chatSystem.DispatchStationAnnouncement(station,
            Loc.GetString(detail.EscapePodsAnnouncement),
            Loc.GetString(SaaeSender),
            playDefaultSound: false,
            colorOverride: detail.Color);
    }
}

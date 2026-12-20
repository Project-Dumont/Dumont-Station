// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.AlertLevel;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Server._Dumont.AlertLevel;

/// <summary>
/// Tracks how long a station has been on its current alert level, for the timed stuff in <see cref="AlertLevelDetail"/>.
/// </summary>
[RegisterComponent, Access(typeof(AlertLevelSystem))]
[AutoGenerateComponentPause]
public sealed partial class AlertLevelTimerComponent : Component
{
    [DataField]
    public string Level = string.Empty;

    /// <summary>
    /// When the level's sound started playing, null while it's still waiting in the S.A.A.E. queue.
    /// </summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan? StartTime;

    [DataField]
    public bool EmergencyAccessDone;

    [DataField]
    public bool EscapePodsDone;

    /// <summary>
    /// Airlocks this level put into emergency access, turned back off when the level changes.
    /// </summary>
    [DataField]
    public HashSet<EntityUid> Airlocks = new();

    /// <summary>
    /// Levels whose sound already played this round.
    /// </summary>
    [DataField]
    public HashSet<string> PlayedSounds = new();
}

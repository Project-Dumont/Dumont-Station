// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Server.AlertLevel;

public sealed partial class AlertLevelDetail
{
    /// <summary>
    /// How long after the alert sound starts every airlock on the station goes into emergency access.
    /// </summary>
    [DataField]
    public TimeSpan? EmergencyAccessDelay;

    /// <summary>
    /// How long after the alert sound starts the escape pods get unlocked.
    /// </summary>
    [DataField]
    public TimeSpan? EscapePodsDelay;

    /// <summary>
    /// Cuts this level's sound when the station switches to another level.
    /// </summary>
    [DataField]
    public bool StopSoundOnChange;

    /// <summary>
    /// Only plays this level's sound the first time the station goes to it.
    /// </summary>
    [DataField]
    public bool PlaySoundOnce;

    [DataField]
    public LocId EscapePodsAnnouncement = "saae-escape-pods-unlocked";
}

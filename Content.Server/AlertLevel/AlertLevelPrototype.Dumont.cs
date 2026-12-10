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

    [DataField]
    public LocId EscapePodsAnnouncement = "saae-escape-pods-unlocked";
}

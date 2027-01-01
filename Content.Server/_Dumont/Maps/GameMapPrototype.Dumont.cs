// SPDX-FileCopyrightText: 2026 Dumont Station contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Server.Maps;

public sealed partial class GameMapPrototype
{
    /// <summary>Disables role timers while this map is the active station map (Dev map testing).</summary>
    [DataField]
    public bool IgnoreRoleTimers;
}

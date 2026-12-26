// SPDX-FileCopyrightText: 2026 Dumont Station contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.GameTicking;
using Content.Server.Maps;
using Content.Shared.CCVar;
using Robust.Shared.Configuration;

namespace Content.Server._Dumont.GameTicking;

/// <summary>
/// Disables role timers while a map with <see cref="GameMapPrototype.IgnoreRoleTimers"/> is active,
/// then restores the previous value when the round returns to the lobby.
/// </summary>
public sealed class DevMapRoleTimersSystem : EntitySystem
{
    [Dependency] private readonly IConfigurationManager _cfg = default!;

    private bool _overridden;
    private bool _originalValue;

    public override void Initialize()
    {
        SubscribeLocalEvent<PostGameMapLoad>(OnPostGameMapLoad);
        SubscribeLocalEvent<GameRunLevelChangedEvent>(OnRunLevelChanged);
    }

    private void OnPostGameMapLoad(PostGameMapLoad ev)
    {
        if (!ev.GameMap.IgnoreRoleTimers)
            return;

        if (!_overridden)
        {
            _originalValue = _cfg.GetCVar(CCVars.GameRoleTimers);
            _overridden = true;
        }

        _cfg.SetCVar(CCVars.GameRoleTimers, false);
    }

    private void OnRunLevelChanged(GameRunLevelChangedEvent ev)
    {
        if (!_overridden || ev.New != GameRunLevel.PreRoundLobby)
            return;

        _cfg.SetCVar(CCVars.GameRoleTimers, _originalValue);
        _overridden = false;
    }
}

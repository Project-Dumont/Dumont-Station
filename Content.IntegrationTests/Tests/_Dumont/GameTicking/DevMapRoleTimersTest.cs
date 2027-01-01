// SPDX-FileCopyrightText: 2026 Dumont Station contributors
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server._Dumont.GameTicking;
using Content.Server.GameTicking;
using Content.Server.Maps;
using Content.Shared.CCVar;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Dumont.GameTicking;

[TestFixture]
[TestOf(typeof(DevMapRoleTimersSystem))]
public sealed class DevMapRoleTimersTest
{
    private const string TestMapId = "DevRoleTimersTestMap";
    private const string DevMapId = "Dev";

    [TestPrototypes]
    private const string Prototypes = @"
- type: gameMap
  id: DevRoleTimersTestMap
  mapName: DevRoleTimersTestMap
  mapPath: /Maps/Test/empty.yml
  minPlayers: 0
  ignoreRoleTimers: true
  stations:
    Empty:
      stationProto: StandardNanotrasenStation
      components:
        - type: StationNameSetup
          mapNameTemplate: DevRoleTimersTestMap
";

    [Test]
    public async Task DevMapDisablesAndRestoresRoleTimers()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var cfg = server.ResolveDependency<IConfigurationManager>();
        var protoManager = server.ResolveDependency<IPrototypeManager>();
        var ticker = server.System<GameTicker>();
        var devMap = protoManager.Index<GameMapPrototype>(TestMapId);

        // Start from a known state so the assertion is independent of the test preset.
        await server.WaitPost(() => cfg.SetCVar(CCVars.GameRoleTimers, true));

        await server.WaitPost(() => ticker.LoadGameMap(devMap, out _));

        await server.WaitAssertion(() =>
        {
            Assert.That(cfg.GetCVar(CCVars.GameRoleTimers), Is.False,
                "loading a map with ignoreRoleTimers must disable role timers");
        });

        await server.WaitPost(() =>
        {
            server.EntMan.EventBus.RaiseEvent(EventSource.Local,
                new GameRunLevelChangedEvent(GameRunLevel.InRound, GameRunLevel.PreRoundLobby));
        });

        await server.WaitAssertion(() =>
        {
            Assert.That(cfg.GetCVar(CCVars.GameRoleTimers), Is.True,
                "returning to the lobby must restore the previous role timers value");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task DevMapOptsIntoIgnoringRoleTimers()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var protoManager = server.ResolveDependency<IPrototypeManager>();
        var devMap = protoManager.Index<GameMapPrototype>(DevMapId);

        await server.WaitAssertion(() =>
        {
            Assert.That(devMap.IgnoreRoleTimers, Is.True,
                "the Dev map prototype must set ignoreRoleTimers: true");
        });

        await pair.CleanReturnAsync();
    }
}

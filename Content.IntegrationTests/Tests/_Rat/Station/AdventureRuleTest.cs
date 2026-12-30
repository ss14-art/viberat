using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.GameTicking;
using Content.Server._Rat.GameTicking;
using Content.Server._Rat.Station;
using Content.Server.Station.Systems;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.Maps;
using Robust.Shared.Exceptions;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Rat.Station;

[TestFixture]
public sealed class AdventureRuleTest : GameTest
{
    private readonly ProtoId<GameMapPrototype> _primaryMap = "RatAdventureRoundPrimary";

    // Load only into this fixture's fresh, non-reusable pair; global test prototypes are
    // visible to unrelated prototype validation and game-preset discovery tests.
    private readonly string _prototypes =
        """
        - type: entity
          id: RatAdventureRoundStation
          parent:
          - BaseStation
          - BaseStationJobsSpawning
          - BaseStationRecords
          name: station sector test
        - type: gameMap
          id: RatAdventureRoundPrimary
          mapName: Test primary
          mapPath: /Maps/Test/empty.yml
          minPlayers: 0
          randomRotation: false
          maxRandomOffset: 0
          stations:
            Empty:
              stationProto: RatAdventureRoundStation
              components:
              - type: StationJobs
                availableJobs:
                  Passenger: [ -1, -1 ]
        - type: gameMap
          id: RatAdventureRoundSecond
          mapName: Test second
          mapPath: /Maps/Test/empty.yml
          minPlayers: 0
          randomRotation: false
          maxRandomOffset: 0
          stations:
            Empty:
              stationProto: RatAdventureRoundStation
              components:
              - type: StationJobs
                availableJobs:
                  Passenger: [ -1, -1 ]
        - type: gameMap
          id: RatAdventureRoundThird
          mapName: Test third
          mapPath: /Maps/Test/empty.yml
          minPlayers: 0
          randomRotation: false
          maxRandomOffset: 0
          stations:
            Empty:
              stationProto: RatAdventureRoundStation
              components:
              - type: StationJobs
                availableJobs:
                  Passenger: [ -1, -1 ]
              - type: StationSpawnPlacement
                position: 100,100
                radius: 0
        - type: gameMap
          id: RatAdventureRoundIncomplete
          mapName: Test incomplete secondary
          mapPath: /Maps/Test/empty.yml
          minPlayers: 0
          randomRotation: false
          maxRandomOffset: 0
          stations:
            Empty:
              stationProto: RatAdventureRoundStation
              components:
              - type: StationJobs
                availableJobs:
                  Passenger: [ -1, -1 ]
            NeverLoaded:
              stationProto: RatAdventureRoundStation
              components:
              - type: StationJobs
                availableJobs:
                  Passenger: [ -1, -1 ]
        - type: entity
          id: RatAdventureRoundRule
          parent: BaseGameRule
          components:
          - type: AdventureRule
            gameMapsByID:
              main:
                gameMapID: RatAdventureRoundPrimary
                posX: 0
                posY: 0
              second:
                gameMapID: RatAdventureRoundSecond
                posX: 0
                posY: 0
              third:
                gameMapID: RatAdventureRoundThird
                posX: 0
                posY: 0
                radius: 32
        - type: gameMapPool
          id: RatAdventureRoundPool
          maps:
          - RatAdventureRoundPrimary
        - type: gamePreset
          id: RatAdventureRoundEnabled
          name: extended-title
          description: extended-description
          supportedMaps: RatAdventureRoundPool
          rules:
          - RatAdventureRoundRule
        - type: gamePreset
          id: RatAdventureRoundDisabled
          name: extended-title
          description: extended-description
          supportedMaps: RatAdventureRoundPool
          rules: []
        - type: entity
          id: RatAdventureRoundLegacyStation
          parent: BaseStation
          name: unconfigured station
        - type: gameMap
          id: RatAdventureRoundUnconfigured
          mapName: Test invalid extra
          mapPath: /Maps/Test/empty.yml
          minPlayers: 0
          stations:
            Empty:
              stationProto: RatAdventureRoundLegacyStation
              components: []
        - type: entity
          id: RatAdventureRoundDuplicateRule
          parent: BaseGameRule
          components:
          - type: AdventureRule
            gameMapsByID:
              main:
                gameMapID: RatAdventureRoundPrimary
                posX: 0
                posY: 0
              duplicate:
                gameMapID: RatAdventureRoundPrimary
                posX: 10
                posY: 10
        - type: entity
          id: RatAdventureRoundMissingPlacementRule
          parent: BaseGameRule
          components:
          - type: AdventureRule
            gameMapsByID:
              main:
                gameMapID: RatAdventureRoundPrimary
                posX: 0
                posY: 0
              missing:
                gameMapID: RatAdventureRoundUnconfigured
        - type: entity
          id: RatAdventureRoundWrongPrimaryRule
          parent: BaseGameRule
          components:
          - type: AdventureRule
            gameMapsByID:
              second:
                gameMapID: RatAdventureRoundSecond
                posX: 0
                posY: 0
              third:
                gameMapID: RatAdventureRoundThird
                posX: 0
                posY: 0
        - type: entity
          id: RatAdventureRoundIncompleteRule
          parent: BaseGameRule
          components:
          - type: AdventureRule
            gameMapsByID:
              main:
                gameMapID: RatAdventureRoundPrimary
                posX: 0
                posY: 0
              incomplete:
                gameMapID: RatAdventureRoundIncomplete
                posX: 100
                posY: 100
        - type: gamePreset
          id: RatAdventureRoundIncompletePreset
          name: extended-title
          description: extended-description
          supportedMaps: RatAdventureRoundPool
          rules: [RatAdventureRoundIncompleteRule]
        - type: gamePreset
          id: RatAdventureRoundDuplicate
          name: extended-title
          description: extended-description
          supportedMaps: RatAdventureRoundPool
          rules: [RatAdventureRoundDuplicateRule]
        - type: gamePreset
          id: RatAdventureRoundMissingPlacement
          name: extended-title
          description: extended-description
          supportedMaps: RatAdventureRoundPool
          rules: [RatAdventureRoundMissingPlacementRule]
        - type: gamePreset
          id: RatAdventureRoundWrongPrimary
          name: extended-title
          description: extended-description
          supportedMaps: RatAdventureRoundPool
          rules: [RatAdventureRoundWrongPrimaryRule]
        """;

    public override PoolSettings PoolSettings => new()
    {
        // Dynamically loaded prototypes survive ordinary dirty pair recycling.
        Fresh = true,
        Destructive = true,
        Dirty = true,
        DummyTicker = false,
        Connected = true,
        InLobby = true,
    };

    [SidedDependency(Side.Server)] private readonly ServerGameTicker _ticker = default!;
    [SidedDependency(Side.Server)] private readonly ServerStationSystem _stations = default!;
    [SidedDependency(Side.Server)] private readonly SharedMapSystem _map = default!;
    [SidedDependency(Side.Server)] private readonly SharedTransformSystem _transform = default!;

    /// <summary>
    /// Starts a real round from the lobby and checks the Adventure rule shares one initialized
    /// DefaultMap, while a preset without the rule loads the ordinary single station.
    /// </summary>
    [TestCase(true, 3)]
    [TestCase(false, 1)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.PreloadGrids), false)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.GridFill), false)]
    public async Task MapsLoadFromLobbyBeforeMapInit(bool enabled, int expected)
    {
        await Pair.LoadPrototypes([_prototypes]);
        Assert.That(_ticker.RunLevel, Is.EqualTo(GameRunLevel.PreRoundLobby));
        await Pair.WaitCommand($"setgamepreset {(enabled ? "RatAdventureRoundEnabled" : "RatAdventureRoundDisabled")}");
        await Pair.WaitCommand("forcemap RatAdventureRoundPrimary");
        await Pair.WaitCommand("startround");
        await Pair.RunUntilSynced();

        await Server.WaitAssertion(() =>
        {
            Assert.That(_ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
            Assert.That(_map.IsInitialized(_ticker.DefaultMap), Is.True);
            Assert.That(SComp<MetaDataComponent>(_map.GetMap(_ticker.DefaultMap)).EntityName, Is.EqualTo("Test primary"));

            var stations = _stations.GetStations()
                .Where(station => SComp<MetaDataComponent>(station.Owner).EntityPrototype?.ID == "RatAdventureRoundStation")
                .ToArray();
            Assert.That(stations, Has.Length.EqualTo(expected));

            // Rule coordinates apply to the load, not to the underlying station prototypes or
            // their component overrides. The third map's original placement is still (100,100).
            if (enabled)
            {
                var defaults = stations.Single(station => SEntMan.HasComponent<StationSpawnPlacementComponent>(station.Owner));
                Assert.That(SComp<StationSpawnPlacementComponent>(defaults.Owner).Position, Is.EqualTo(new Vector2(100, 100)));
                var third = _stations.GetLargestGrid(defaults.Owner)!.Value;
                Assert.That(_transform.GetWorldPosition(third).Length(), Is.LessThanOrEqualTo(32f));
            }

            var grids = stations.Select(station => _stations.GetLargestGrid(station.Owner)!.Value).ToArray();
            Assert.That(grids.Distinct().Count(), Is.EqualTo(expected));

            // Primary has exactly the requested point. Other stations share this MapId without
            // intersecting, and none was loaded twice when the round initialized the map.
            Assert.That(grids.Count(grid => _transform.GetWorldPosition(grid) == Vector2.Zero), Is.EqualTo(1));
            foreach (var grid in grids)
                Assert.That(SComp<TransformComponent>(grid).MapID, Is.EqualTo(_ticker.DefaultMap));

            Box2 Bounds(EntityUid grid)
            {
                var local = SComp<MapGridComponent>(grid).LocalAABB;
                var (pos, rot) = _transform.GetWorldPositionRotation(grid);
                return new Box2Rotated(local.Translated(pos), rot, pos).CalcBoundingBox()
                    .Union(_transform.GetWorldMatrix(grid).TransformBox(local));
            }

            for (var i = 0; i < grids.Length; i++)
            for (var j = i + 1; j < grids.Length; j++)
                Assert.That(Bounds(grids[i]).Intersects(Bounds(grids[j])), Is.False);
        });
        AssertPairHealthy();
    }

    /// <summary>
    /// Invalid sector configuration stops repeated lobby attempts without retaining partially loaded
    /// maps or stations, preserves existing maps and stations, and permits recovery after restart.
    /// </summary>
    [TestCase("RatAdventureRoundDuplicate", "repeats gameMapID")]
    [TestCase("RatAdventureRoundMissingPlacement", "needs rule coordinates or StationSpawnPlacement defaults")]
    [TestCase("RatAdventureRoundWrongPrimary", "must include the normally selected primary map")]
    [TestCase("RatAdventureRoundIncompletePreset", "AdventureRule map RatAdventureRoundIncomplete did not initialize every configured station")]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.PreloadGrids), false)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.GridFill), false)]
    public async Task InvalidSectorConfigurationStopsOnce(string preset, string diagnostic)
    {
        await Pair.LoadPrototypes([_prototypes]);
        var expectedErrors = 0;
        Pair.ServerLogHandler.JudgeLog += (_, message) =>
        {
            var text = message.RenderMessage();
            if (!text.Contains("AdventureRule could not load the sector:") || !text.Contains(diagnostic))
                return false;

            expectedErrors++;
            return true;
        };

        await Pair.WaitCommand($"setgamepreset {preset}");
        await Pair.WaitCommand("forcemap RatAdventureRoundPrimary");

        // The rollback must preserve a real pre-existing map and its station, not just empty sets.
        MapId[] oldMaps = [];
        EntityUid[] oldStations = [];
        await Server.WaitAssertion(() =>
        {
            var grid = _ticker.LoadGameMap(SProtoMan.Index(_primaryMap), out var mapId).Single();
            var station = _stations.GetOwningStation(grid);
            oldMaps = _map.GetAllMapIds().ToArray();
            oldStations = _stations.GetStations().Select(existing => existing.Owner).ToArray();
            Assert.That(oldMaps, Does.Contain(mapId));
            Assert.That(station, Is.Not.Null);
            Assert.That(oldStations, Does.Contain(station!.Value));
            Assert.That(_map.MapExists(_ticker.DefaultMap), Is.False);
        });

        void AssertRejected()
        {
            Assert.That(_ticker.RunLevel, Is.EqualTo(GameRunLevel.PreRoundLobby));
            Assert.That(_ticker.Paused, Is.True);
            Assert.That(_map.MapExists(_ticker.DefaultMap), Is.False);
            Assert.That(_map.GetAllMapIds(), Is.EquivalentTo(oldMaps));
            Assert.That(_stations.GetStations().Select(station => station.Owner), Is.EquivalentTo(oldStations));
            Assert.That(_ticker.GetAddedGameRules<AdventureRuleComponent>().Count(), Is.EqualTo(1));
            Assert.That(expectedErrors, Is.EqualTo(1));
        }

        await Pair.WaitCommand("startround");
        await Pair.RunUntilSynced();
        await Server.WaitAssertion(AssertRejected);

        await Pair.WaitCommand("startround");
        await Pair.RunUntilSynced();
        await Server.WaitAssertion(AssertRejected);

        await Pair.WaitCommand("setgamepreset RatAdventureRoundEnabled");
        await Pair.WaitCommand("restartroundnow");
        await Pair.WaitCommand("forcemap RatAdventureRoundPrimary");
        await Pair.WaitCommand("startround");
        await Pair.RunUntilSynced();

        await Server.WaitAssertion(() =>
        {
            Assert.That(_ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
            Assert.That(_map.IsInitialized(_ticker.DefaultMap), Is.True);
            Assert.That(_ticker.Paused, Is.False);
            var stations = _stations.GetStations()
                .Where(station => SComp<MetaDataComponent>(station.Owner).EntityPrototype?.ID == "RatAdventureRoundStation")
                .ToArray();
            Assert.That(stations, Has.Length.EqualTo(3));
            foreach (var station in stations)
                Assert.That(SComp<TransformComponent>(_stations.GetLargestGrid(station.Owner)!.Value).MapID,
                    Is.EqualTo(_ticker.DefaultMap));
            Assert.That(expectedErrors, Is.EqualTo(1));
        });
        AssertPairHealthy();
    }

    private void AssertPairHealthy()
    {
        // Destructive pairs are not returned to the pool. Retain the usual live-instance
        // and runtime exception checks on the successful test path before that disposal.
        Assert.That(Server.IsAlive, Is.True);
        Assert.That(Client.IsAlive, Is.True);
        Assert.That(Server.Resolve<IRuntimeLog>().ExceptionCount, Is.Zero);
        Assert.That(Client.Resolve<IRuntimeLog>().ExceptionCount, Is.Zero);
    }
}

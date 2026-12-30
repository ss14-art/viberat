using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._Rat.Station;
using Content.Server.GameTicking;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Content.Server.Station.Systems;
using Content.Shared.CCVar;
using Content.Shared.Maps;
using Content.Shared.Station.Components;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Manager;
using Robust.Shared.Serialization.Markdown.Mapping;
using Robust.Shared.Serialization.Markdown.Value;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._Rat.Station;

[TestFixture]
public sealed class StationSpawnPlacementTest : GameTest
{
    // These IDs belong to the fixture-only prototype pool, not shipped resources.
    private readonly ProtoId<GameMapPrototype> PlacementMap = "RatPlacementTestMap";
    private readonly ProtoId<GameMapPrototype> PlacementBoxMap = "RatPlacementBoxTestMap";

    [TestPrototypes]
    private const string Prototypes =
        """
        - type: entity
          id: RatPlacementPlainTestStation
          parent: BaseStation
          name: test station
        - type: entity
          id: RatPlacementFixedTestStation
          parent: RatPlacementPlainTestStation
          components:
          - type: StationSpawnPlacement
            position: 100,-120
        - type: entity
          id: RatPlacementTestDock
          components:
          - type: Transform
            anchored: true
          - type: Docking
        - type: gameMap
          id: RatPlacementTestMap
          mapName: Test placement
          mapPath: /Maps/Test/empty.yml
          minPlayers: 0
          stations:
            Empty:
              stationProto: RatPlacementFixedTestStation
              components: []
            Bravo:
              stationProto: RatPlacementFixedTestStation
              components:
              - type: StationSpawnPlacement
                position: -200,400
                radius: 32
            Charlie:
              stationProto: RatPlacementPlainTestStation
              components: []
            Tiny:
              stationProto: RatPlacementPlainTestStation
              components:
              - type: StationSpawnPlacement
                position: 0.000000103,0
            Huge:
              stationProto: RatPlacementPlainTestStation
              components:
              - type: StationSpawnPlacement
                position: 1000000000,1000000000
            Same1:
              stationProto: RatPlacementFixedTestStation
              components: []
            Same2:
              stationProto: RatPlacementFixedTestStation
              components: []
            Same3:
              stationProto: RatPlacementFixedTestStation
              components: []
            Same4:
              stationProto: RatPlacementFixedTestStation
              components: []
            Same5:
              stationProto: RatPlacementFixedTestStation
              components: []
            Same6:
              stationProto: RatPlacementFixedTestStation
              components: []
        - type: gameMap
          id: RatPlacementBoxTestMap
          mapName: Test Box placement
          mapPath: /Maps/box.yml
          minPlayers: 0
          stations:
            Boxstation:
              stationProto: RatPlacementFixedTestStation
              components: []
        """;

    [SidedDependency(Side.Server)] private readonly SharedMapSystem _map = default!;
    [SidedDependency(Side.Server)] private readonly SharedTransformSystem _transform = default!;
    [SidedDependency(Side.Server)] private readonly ServerStationSystem _stations = default!;
    [SidedDependency(Side.Server)] private readonly ISerializationManager _serialization = default!;

    /// <summary>
    /// A single map-load event positions station groups independently, preserving rotations,
    /// attached contents and the map-loader positions of unconfigured stations and loose grids.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    [RunOnSide(Side.Server)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.PreloadGrids), false)]
    public void PlacesOnlyConfiguredStationGroups(bool companionBlocked)
    {
        _map.CreateMap(out var mapId, runMapInit: false);
        var grids = new List<EntityUid>();
        try
        {
            var annex = CreateGrid(mapId, "Empty", new Vector2(49, 64));
            var primary = CreateGrid(mapId, "Empty", new Vector2(10, 20), 20);
            var scattered = CreateGrid(mapId, "Bravo", new Vector2(-30, 50));
            var legacy = CreateGrid(mapId, "Charlie", new Vector2(25, -40));
            var unowned = CreateGrid(mapId, "", new Vector2(99, 50));
            var companion = CreateGrid(mapId, "", new Vector2(50, 64));
            var secondCompanion = CreateGrid(mapId, "", new Vector2(51, 64));
            grids.AddRange([annex, primary, scattered, legacy, unowned, companion, secondCompanion]);

            var previous = new HashSet<EntityUid>();
            EntityUid? obstacle = null;
            if (companionBlocked)
            {
                // At the requested position, only the untagged companion intersects this grid.
                obstacle = CreateGrid(mapId, "", new Vector2(140, -76));
                previous.Add(obstacle.Value);
            }

            var (dockA, dockB) = DockAdjacent(annex, companion);
            var (dockC, dockD) = DockAdjacent(companion, secondCompanion);
            var joint1 = dockA.DockJoint;
            var joint2 = dockC.DockJoint;
            Assert.That(joint1, Is.Not.Null);
            Assert.That(joint2, Is.Not.Null);
            var rotation = Angle.FromDegrees(31);
            _transform.SetLocalRotation(primary, rotation);
            var child = SEntMan.SpawnAttachedTo(null, new EntityCoordinates(primary, 2.5f, .5f));
            var oldChildPosition = _transform.GetWorldPosition(child);

            var map = SProtoMan.Index(PlacementMap);
            SEntMan.EventBus.RaiseEvent(EventSource.Local, new PostGameMapLoad(map, mapId,
                [annex, primary, scattered, legacy, unowned, companion], null, previous));

            var target = _transform.GetWorldPosition(primary);
            if (companionBlocked)
            {
                Assert.That(target, Is.Not.EqualTo(new Vector2(100, -120)));
                Assert.That(_transform.GetWorldPosition(obstacle!.Value), Is.EqualTo(new Vector2(140, -76)));
                Assert.That(Bounds(companion).Intersects(Bounds(obstacle.Value)), Is.False);
                Assert.That(Bounds(secondCompanion).Intersects(Bounds(obstacle.Value)), Is.False);
                Assert.That(Bounds(primary).Intersects(Bounds(obstacle.Value)), Is.False);
            }
            else
            {
                Assert.That(target, Is.EqualTo(new Vector2(100, -120)));
            }

            Assert.That(Vector2.Distance(_transform.GetWorldPosition(annex), target + new Vector2(39, 44)), Is.LessThan(0.001f));
            Assert.That(_transform.GetWorldRotation(primary).Degrees, Is.EqualTo(31).Within(0.0001));
            Assert.That(SComp<TransformComponent>(child).ParentUid, Is.EqualTo(primary));
            Assert.That(Vector2.Distance(_transform.GetWorldPosition(child), oldChildPosition + target - new Vector2(10, 20)),
                Is.LessThan(0.0001f));
            Assert.That(Vector2.Distance(_transform.GetWorldPosition(scattered), new Vector2(-200, 400)),
                Is.LessThanOrEqualTo(32f));
            Assert.That(_transform.GetWorldPosition(legacy), Is.EqualTo(new Vector2(25, -40)));
            Assert.That(_transform.GetWorldPosition(unowned), Is.EqualTo(new Vector2(99, 50)));
            Assert.That(Vector2.Distance(_transform.GetWorldPosition(companion), target + new Vector2(40, 44)), Is.LessThan(0.001f));
            Assert.That(Vector2.Distance(_transform.GetWorldPosition(secondCompanion), target + new Vector2(41, 44)), Is.LessThan(0.001f));
            Assert.That(_stations.GetOwningStation(companion), Is.Null);
            Assert.That(_stations.GetOwningStation(secondCompanion), Is.Null);
            Assert.That(dockA.DockJoint, Is.SameAs(joint1));
            Assert.That(dockB.DockJoint, Is.SameAs(joint1));
            Assert.That(dockC.DockJoint, Is.SameAs(joint2));
            Assert.That(dockD.DockJoint, Is.SameAs(joint2));
            Assert.That(_stations.GetOwningStation(primary), Is.Not.Null);
            Assert.That(_stations.GetOwningStation(primary), Is.EqualTo(_stations.GetOwningStation(annex)));
            Assert.That(_stations.GetOwningStation(scattered), Is.Not.EqualTo(_stations.GetOwningStation(primary)));
        }
        finally
        {
            // Station containers live in nullspace; deleting their map alone does not remove them.
            foreach (var station in grids.Select(grid => _stations.GetOwningStation(grid)).OfType<EntityUid>().Distinct().ToArray())
                SEntMan.DeleteEntity(station);
            _map.DeleteMap(mapId);
        }
    }

    [Test]
    [RunOnSide(Side.Server)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.PreloadGrids), false)]
    public void SixGroupsShareRequestedCenterWithoutOverlap()
    {
        _map.CreateMap(out var mapId, runMapInit: false);
        var grids = new List<EntityUid>();
        try
        {
            for (var i = 1; i <= 6; i++)
                grids.Add(CreateGrid(mapId, $"Same{i}", new Vector2(i * 100, i * 100), 10));

            var legacy = CreateGrid(mapId, "Charlie", new Vector2(111, -120));
            var external = CreateGrid(mapId, "", new Vector2(89, -120));
            var proto = SProtoMan.Index(PlacementMap);
            SEntMan.EventBus.RaiseEvent(EventSource.Local,
                new PostGameMapLoad(proto, mapId, [.. grids, legacy], null, new HashSet<EntityUid> { external }));

            // The first station has a clear exact request; subsequent overlapping requests move.
            grids.Add(legacy); // Also clean up the legacy station if an assertion fails.
            Assert.That(_transform.GetWorldPosition(grids[0]), Is.EqualTo(new Vector2(100, -120)));
            Assert.That(_transform.GetWorldPosition(legacy), Is.EqualTo(new Vector2(111, -120)));
            Assert.That(_transform.GetWorldPosition(external), Is.EqualTo(new Vector2(89, -120)));
            AssertSeparated([.. grids, external]);
            Assert.That(grids.Take(6).Select(grid => _stations.GetOwningStation(grid)).Distinct().Count(), Is.EqualTo(6));
        }
        finally
        {
            foreach (var station in grids.Select(grid => _stations.GetOwningStation(grid)).OfType<EntityUid>().Distinct().ToArray())
                SEntMan.DeleteEntity(station);
            _map.DeleteMap(mapId);
        }
    }

    /// <summary>Multiple genuine map-file merges at the same requested offset on an initialized map.</summary>
    [Test]
    [RunOnSide(Side.Server)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.PreloadGrids), false)]
    public void SixMapFileMergesShareCenterWithoutOverlap()
    {
        _map.CreateMap(out var mapId, runMapInit: true);
        var grids = new List<EntityUid>();
        try
        {
            var proto = SProtoMan.Index(PlacementMap);
            var center = new Vector2(100, -120);
            for (var i = 0; i < 6; i++)
            {
                var grid = SEntMan.System<ServerGameTicker>().MergeGameMap(proto, mapId,
                    offset: center, rot: Angle.FromDegrees(i * 15)).Single();
                grids.Add(grid);
                Assert.That(SComp<TransformComponent>(grid).MapID, Is.EqualTo(mapId));
            }

            Assert.That(_transform.GetWorldPosition(grids[0]), Is.EqualTo(center));
            AssertSeparated(grids);
            Assert.That(grids.Select(grid => _stations.GetOwningStation(grid)).Distinct().Count(), Is.EqualTo(6));
        }
        finally
        {
            foreach (var station in grids.Select(grid => _stations.GetOwningStation(grid)).OfType<EntityUid>().Distinct().ToArray())
                SEntMan.DeleteEntity(station);
            _map.DeleteMap(mapId);
        }
    }

    private Box2 Bounds(EntityUid grid)
    {
        var local = SComp<MapGridComponent>(grid).LocalAABB;
        var (position, rotation) = _transform.GetWorldPositionRotation(grid);
        var proxy = new Box2Rotated(local.Translated(position), rotation, position).CalcBoundingBox();
        return proxy.Union(_transform.GetWorldMatrix(grid).TransformBox(local));
    }

    private void AssertSeparated(IReadOnlyList<EntityUid> grids)
    {
        for (var i = 0; i < grids.Count; i++)
        {
            for (var j = i + 1; j < grids.Count; j++)
            {
                Assert.That(Bounds(grids[i]).Intersects(Bounds(grids[j])), Is.False,
                    $"Grid {grids[i]} overlaps {grids[j]}");
            }
        }
    }

    /// <summary>
    /// The actual map-file merge path must use the station prototype's position, not the loader offset.
    /// </summary>
    [Test]
    [RunOnSide(Side.Server)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.PreloadGrids), false)]
    public void MergingMapFileHonorsStationPlacement()
    {
        _map.CreateMap(out var mapId, runMapInit: true);
        EntityUid? station = null;
        try
        {
            var external = CreateGrid(mapId, "", new Vector2(999, -999));
            var proto = SProtoMan.Index(PlacementMap);
            var grid = SEntMan.System<ServerGameTicker>().MergeGameMap(proto, mapId,
                offset: new Vector2(700, 800), rot: Angle.FromDegrees(90)).Single();
            station = _stations.GetOwningStation(grid);
            Assert.That(station, Is.Not.Null);
            Assert.That(_transform.GetWorldPosition(grid), Is.EqualTo(new Vector2(100, -120)));
            Assert.That(_transform.GetWorldRotation(grid).Degrees, Is.EqualTo(90).Within(0.0001));
            Assert.That(_transform.GetWorldPosition(external), Is.EqualTo(new Vector2(999, -999)));
        }
        finally
        {
            if (station is { } owner)
                SEntMan.DeleteEntity(owner);
            _map.DeleteMap(mapId);
        }
    }

    [TestCase(true, true)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [RunOnSide(Side.Server)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.PreloadGrids), false)]
    public void RejectsExternalAndCrossStationDockBeforeAnyPlacement(bool external, bool snapshot)
    {
        _map.CreateMap(out var mapId, runMapInit: false);
        try
        {
            var independent = CreateGrid(mapId, "Empty", new Vector2(1, 2));
            var blocked = CreateGrid(mapId, "Bravo", new Vector2(10, 20));
            var companion = CreateGrid(mapId, external ? "" : "Charlie", new Vector2(11, 20));
            var (dockA, dockB) = DockAdjacent(blocked, companion);
            var joint = dockA.DockJoint;
            Assert.That(joint, Is.Not.Null);

            var proto = SProtoMan.Index(PlacementMap);
            EntityUid[] grids = external ? [independent, blocked] : [independent, blocked, companion];
            var previous = external ? new HashSet<EntityUid> { companion } : new HashSet<EntityUid>();
            var loadEvent = snapshot
                ? new PostGameMapLoad(proto, mapId, grids, null, previous)
                : new PostGameMapLoad(proto, mapId, grids, null);
            Assert.That(() => SEntMan.EventBus.RaiseEvent(EventSource.Local, loadEvent),
                Throws.TypeOf<InvalidOperationException>());

            Assert.That(_transform.GetWorldPosition(independent), Is.EqualTo(new Vector2(1, 2)));
            Assert.That(_transform.GetWorldPosition(blocked), Is.EqualTo(new Vector2(10, 20)));
            Assert.That(_transform.GetWorldPosition(companion), Is.EqualTo(new Vector2(11, 20)));
            Assert.That(_stations.GetOwningStation(independent), Is.Null);
            Assert.That(_stations.GetOwningStation(blocked), Is.Null);
            Assert.That(dockA.DockJoint, Is.SameAs(joint));
            Assert.That(dockB.DockJoint, Is.SameAs(joint));
        }
        finally
        {
            _map.DeleteMap(mapId);
        }
    }

    // The tiny move is large enough at the primary origin, but rounds to 3 ULPs at .25,
    // a nonzero movement smaller than the transform setter's 1e-7 tolerance.
    [TestCase("Tiny")]
    [TestCase("Huge")]
    [RunOnSide(Side.Server)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.PreloadGrids), false)]
    public void RejectsUnrepresentableRelativePlacement(string stationId)
    {
        _map.CreateMap(out var mapId, runMapInit: false);
        try
        {
            var primary = CreateGrid(mapId, stationId, Vector2.Zero, 20);
            var position = new Vector2(.25f, 10);
            var secondary = CreateGrid(mapId, stationId, position);
            var proto = SProtoMan.Index(PlacementMap);
            Assert.That(() => SEntMan.EventBus.RaiseEvent(EventSource.Local,
                    new PostGameMapLoad(proto, mapId, [primary, secondary], null)),
                Throws.TypeOf<InvalidOperationException>());
            Assert.That(_transform.GetWorldPosition(primary), Is.EqualTo(Vector2.Zero));
            Assert.That(_transform.GetWorldPosition(secondary), Is.EqualTo(position));
        }
        finally
        {
            _map.DeleteMap(mapId);
        }
    }

    [Test]
    [RunOnSide(Side.Server)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.PreloadGrids), false)]
    public void RejectsJointToOffGridBody()
    {
        var mapUid = _map.CreateMap(out var mapId, runMapInit: false);
        try
        {
            var grid = CreateGrid(mapId, "Empty", new Vector2(10, 20));
            var body = SEntMan.SpawnAttachedTo("CrateGenericSteel", new EntityCoordinates(mapUid, 99, 99));
            var joint = SEntMan.System<SharedJointSystem>().CreateWeldJoint(grid, body);
            var proto = SProtoMan.Index(PlacementMap);
            Assert.That(() => SEntMan.EventBus.RaiseEvent(EventSource.Local,
                    new PostGameMapLoad(proto, mapId, [grid], null, new HashSet<EntityUid>())),
                Throws.TypeOf<InvalidOperationException>());
            Assert.That(_transform.GetWorldPosition(grid), Is.EqualTo(new Vector2(10, 20)));
            Assert.That(_transform.GetWorldPosition(body), Is.EqualTo(new Vector2(99, 99)));
            Assert.That(joint.BodyBUid, Is.EqualTo(body));
        }
        finally
        {
            _map.DeleteMap(mapId);
        }
    }

    /// <summary>
    /// Load the real Box map with its serialized dock/joint, retaining its original geometry
    /// as the oracle rather than hard-coding editor coordinates that may change.
    /// </summary>
    [Test]
    [RunOnSide(Side.Server)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.PreloadGrids), false)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.GridFill), false)]
    public void MovesSerializedBoxDockWithStation()
    {
        var loader = SEntMan.System<MapLoaderSystem>();
        Assert.That(loader.TryLoadGeneric(new ResPath("/Maps/box.yml"), out var loaded), Is.True);
        EntityUid? station = null;
        try
        {
            var mapId = loaded!.Maps.Single().Comp.MapId;
            var grids = loaded.Grids.Select(grid => grid.Owner).ToList();
            var primary = grids.Single(grid => SEntMan.HasComponent<BecomesStationComponent>(grid));

            var docks = SEntMan.System<DockingSystem>().GetDocks(primary);
            var dock = docks.First(d => d.Comp.DockedWith is { } other &&
                SComp<TransformComponent>(other).GridUid is { } peerGrid && peerGrid != primary);
            var otherDockUid = dock.Comp.DockedWith!.Value;
            var otherDock = SComp<DockingComponent>(otherDockUid);
            var companion = SComp<TransformComponent>(otherDockUid).GridUid!.Value;
            Assert.That(grids, Does.Contain(companion));
            Assert.That(SEntMan.HasComponent<BecomesStationComponent>(companion), Is.False);
            var difference = _transform.GetWorldPosition(companion) - _transform.GetWorldPosition(primary);
            var joint = dock.Comp.DockJoint;
            Assert.That(joint, Is.Not.Null);

            var proto = SProtoMan.Index(PlacementBoxMap);
            SEntMan.EventBus.RaiseEvent(EventSource.Local, new PostGameMapLoad(proto, mapId, grids, null));
            station = _stations.GetOwningStation(primary);
            Assert.That(station, Is.Not.Null);
            Assert.That(_transform.GetWorldPosition(primary), Is.EqualTo(new Vector2(100, -120)));
            Assert.That(Vector2.Distance(_transform.GetWorldPosition(companion) -
                _transform.GetWorldPosition(primary), difference), Is.LessThan(0.0001f));
            Assert.That(_stations.GetOwningStation(companion), Is.Null);
            Assert.That(dock.Comp.DockJoint, Is.SameAs(joint));
            Assert.That(otherDock.DockJoint, Is.SameAs(joint));
        }
        finally
        {
            if (station is { } owner)
                SEntMan.DeleteEntity(owner);
            loader.Delete(loaded!);
        }
    }

    /// <summary>
    /// Invalid placement data must be rejected when it is deserialized, not turned into an invalid transform.
    /// </summary>
    [Test]
    [RunOnSide(Side.Server)]
    public void RejectsInvalidPrototypeData()
    {
        foreach (var (position, radius) in new[]
                 {
                     ("0,0", "-1"), ("0,0", "NaN"), ("NaN,0", "0"),
                     ("Infinity,0", "0"), ("0,0", "Infinity"), ("0,0", "-Infinity"),
                     ("3e38,0", "1e38"),
                 })
        {
            var data = new MappingDataNode
            {
                { "position", new ValueDataNode(position) },
                { "radius", new ValueDataNode(radius) },
            };
            Assert.That(() => _serialization.Read<StationSpawnPlacementComponent>(data), Throws.Exception);
        }

        Assert.That(() => _serialization.Read<StationSpawnPlacementComponent>(new MappingDataNode()), Throws.Exception);
    }

    private EntityUid CreateGrid(MapId mapId, string stationId, Vector2 position, int length = 1)
    {
        var grid = _map.CreateGridEntity(mapId);
        for (var x = 0; x < length; x++)
            _map.SetTile(grid, new Vector2i(x, 0), new Tile(1));

        _transform.SetLocalPosition(grid.Owner, position);
        if (stationId != "")
        {
            var tag = _serialization.Read<BecomesStationComponent>(new MappingDataNode
            {
                { "id", new ValueDataNode(stationId) },
            });
            SEntMan.AddComponent(grid.Owner, tag);
        }

        return grid.Owner;
    }

    private (DockingComponent A, DockingComponent B) DockAdjacent(EntityUid a, EntityUid b)
    {
        var portA = SEntMan.SpawnAttachedTo("RatPlacementTestDock", new EntityCoordinates(a, .5f, .5f));
        var portB = SEntMan.SpawnAttachedTo("RatPlacementTestDock", new EntityCoordinates(b, .5f, .5f));
        _transform.SetLocalRotation(portA, Angle.FromDegrees(90));
        _transform.SetLocalRotation(portB, Angle.FromDegrees(-90));

        var dockA = SComp<DockingComponent>(portA);
        var dockB = SComp<DockingComponent>(portB);
        SEntMan.System<DockingSystem>().Dock((portA, dockA), (portB, dockB));
        return (dockA, dockB);
    }
}

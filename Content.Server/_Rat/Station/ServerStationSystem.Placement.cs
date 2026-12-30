using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Content.Server._Rat.Station;
using Content.Server.GameTicking;
using Content.Server.Shuttles.Components;
using Content.Shared.Station;
using Content.Shared.Station.Components;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server.Station.Systems;

public sealed partial class ServerStationSystem
{
    [Dependency] private SharedTransformSystem _placementTransforms = default!;

    // StationConfig uses full component overrides when spawning its station, not a per-field merge.
    internal static bool TryGetStationPlacement(
        StationConfig config,
        IPrototypeManager prototypes,
        IComponentFactory factory,
        [NotNullWhen(true)] out StationSpawnPlacementComponent? placement)
    {
        if (config.StationComponentOverrides.TryGetComponent(factory, out placement))
            return true;

        return prototypes.TryIndex(config.StationPrototype, out var prototype) &&
            prototype.TryComp(out placement, factory);
    }

    // Build the whole map's placement plan before moving a single grid or starting any station.
    // This is also why we cannot put the placement in a separate StationPostInit handler.
    private void PlaceStationGrids(PostGameMapLoad ev, Dictionary<string, List<EntityUid>> groups)
    {
        var configured = new List<(string Id, StationSpawnPlacementComponent Placement, List<EntityUid> Grids)>();
        foreach (var (id, grids) in groups)
        {
            if (ev.GameMap.Stations.TryGetValue(id, out var config) &&
                TryGetStationPlacement(config, ProtoMan, Factory, out var placement))
            {
                configured.Add((id, placement, grids));
            }
        }

        if (configured.Count == 0)
            return;

        var owners = new Dictionary<EntityUid, string>();
        foreach (var (id, grids) in groups)
        {
            foreach (var grid in grids)
                owners.Add(grid, id);
        }

        var connections = GetStationPlacementConnections();
        // Legacy event callers do not have a pre-load identity snapshot. Only the loader-supplied
        // grid set is known to belong to this operation, so never follow an unknown outside grid.
        var loadedGrids = ev.ExistingGrids == null ? new HashSet<EntityUid>(ev.Grids) : null;
        var positions = new Dictionary<EntityUid, Vector2>();

        foreach (var (id, placement, grids) in configured)
        {
            var primary = grids[0];
            var largestArea = -1f;
            foreach (var grid in grids)
            {
                var area = Box2.Area(Comp<MapGridComponent>(grid).LocalAABB);
                if (area > largestArea || area == largestArea && grid.CompareTo(primary) < 0)
                {
                    largestArea = area;
                    primary = grid;
                }
            }

            // Untagged companions must keep the original relative position. Do not select them as
            // the primary anchor and do not add them to station membership.
            var group = new HashSet<EntityUid>(grids);
            var pending = new Queue<EntityUid>(grids);
            while (pending.TryDequeue(out var grid))
            {
                if (!TryComp<MapGridComponent>(grid, out _) ||
                    !TryComp<TransformComponent>(grid, out var xform) ||
                    xform.MapID != ev.Map || xform.MapUid == null ||
                    xform.ParentUid != xform.MapUid || xform.Anchored ||
                    ev.ExistingGrids?.Contains(grid) == true ||
                    loadedGrids?.Contains(grid) == false ||
                    HasComp<StationMemberComponent>(grid))
                {
                    throw new InvalidOperationException(
                        $"Cannot position station {id}: its dock/joint connects to existing or non-movable entity {grid}.");
                }

                if (owners.TryGetValue(grid, out var owner) ? owner != id : HasComp<BecomesStationComponent>(grid))
                {
                    throw new InvalidOperationException(
                        $"Cannot position station {id}: grid {grid} belongs to another station group.");
                }

                if (!connections.TryGetValue(grid, out var adjacent))
                    continue;

                foreach (var companion in adjacent)
                {
                    if (group.Add(companion))
                        pending.Enqueue(companion);
                }
            }

            var origin = Transform(primary).LocalPosition;
            var target = SampleStationPosition(placement.Position, placement.Radius, Random);
            foreach (var grid in group)
            {
                var pos = Transform(grid).LocalPosition;
                // Keep the relative offset separate: the primary must land at target, even on a large map.
                var result = new Vector2((float) (target.X + ((double) pos.X - origin.X)),
                    (float) (target.Y + ((double) pos.Y - origin.Y)));
                if (!float.IsFinite(result.X) || !float.IsFinite(result.Y))
                    throw new InvalidOperationException($"Positioning station {id} would overflow the map coordinates.");

                if (pos != result && pos.EqualsApprox(result))
                {
                    throw new InvalidOperationException(
                        $"Cannot position station {id}: movement of grid {grid} is below transform precision.");
                }

                // Each member may round in the opposite direction. Keep individual offset errors
                // below half the solver's linear slop so every pair retains its relative geometry
                // to within the engine's collision tolerance, even at very large coordinates.
                var errorX = ((double) result.X - target.X) - ((double) pos.X - origin.X);
                var errorY = ((double) result.Y - target.Y) - ((double) pos.Y - origin.Y);
                const double tolerance = PhysicsConstants.LinearSlop / 2.0;
                if (errorX * errorX + errorY * errorY > tolerance * tolerance)
                {
                    throw new InvalidOperationException(
                        $"Cannot position station {id}: map coordinate precision would distort grid {grid}.");
                }

                if (!positions.TryAdd(grid, result))
                    throw new InvalidOperationException($"Cannot position station {id}: conflicting placement for grid {grid}.");
            }
        }

        // All member grids are map children. Moving their roots carries their contents, not unrelated map entities.
        // No physics update takes place between these moves; existing welds retain their local anchors.
        foreach (var (grid, position) in positions)
            _placementTransforms.SetLocalPosition(grid, position);
    }

    // Docking state is restored during ComponentStartup; initialized map merges may already have
    // created additional grid fills. Build an undirected graph from real dock endpoints and joints,
    // including the case where a joint connects bodies on different grids.
    private Dictionary<EntityUid, HashSet<EntityUid>> GetStationPlacementConnections()
    {
        var connections = new Dictionary<EntityUid, HashSet<EntityUid>>();

        EntityUid Root(EntityUid uid)
        {
            return TryComp<TransformComponent>(uid, out var transform) ? transform.GridUid ?? uid : uid;
        }

        void Link(EntityUid a, EntityUid b)
        {
            a = Root(a);
            b = Root(b);
            if (a == b)
                return;

            if (!connections.TryGetValue(a, out var connectionsA))
                connections.Add(a, connectionsA = new HashSet<EntityUid>());
            if (!connections.TryGetValue(b, out var connectionsB))
                connections.Add(b, connectionsB = new HashSet<EntityUid>());

            connectionsA.Add(b);
            connectionsB.Add(a);
        }

        var docks = AllEntityQuery<DockingComponent>();
        while (docks.MoveNext(out var uid, out var dock))
        {
            if (dock.DockedWith is { } other)
                Link(uid, other);
        }

        var joints = AllEntityQuery<JointComponent>();
        while (joints.MoveNext(out _, out var jointComponent))
        {
            foreach (var joint in jointComponent.GetJoints.Values)
                Link(joint.BodyAUid, joint.BodyBUid);
        }

        return connections;
    }

    internal static Vector2 SampleStationPosition(Vector2 center, float radius, IRobustRandom random)
    {
        if (radius == 0f)
            return center;

        // Uniform area: the probability of falling inside radius r is (r / radius)^2.
        var distance = radius * Math.Sqrt(random.NextDouble());
        var (sin, cos) = Math.SinCos(Math.Tau * random.NextDouble());
        var x = center.X + distance * cos;
        var y = center.Y + distance * sin;

        // Round toward the centre instead of rounding out of a small disc at large map coordinates.
        return new Vector2(RoundInward(x, center.X), RoundInward(y, center.Y));
    }

    private static float RoundInward(double value, float center)
    {
        var rounded = (float) value;
        if (rounded > center && rounded > value)
            return MathF.BitDecrement(rounded);
        if (rounded < center && rounded < value)
            return MathF.BitIncrement(rounded);
        return rounded;
    }
}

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

    // Per-load rule parameters override the station prototype without changing reusable prototype data.
    internal static bool TryResolveStationPlacement(
        StationConfig config,
        IPrototypeManager prototypes,
        IComponentFactory factory,
        StationPlacementOverride? request,
        out (Vector2 Position, float Radius) placement)
    {
        TryGetStationPlacement(config, prototypes, factory, out var defaults);
        var position = request?.Position ?? defaults?.Position;
        if (position == null)
        {
            placement = default;
            return false;
        }

        // An explicitly requested position without a radius is fixed. With no requested position,
        // inherit the prototype's radius unless the rule specifies a replacement.
        var radius = request?.Radius ?? (request?.Position != null ? 0f : defaults?.Radius ?? 0f);
        StationSpawnPlacementComponent.ValidatePlacement(position.Value, radius);
        placement = (position.Value, radius);
        return true;
    }

    // Build the whole map's placement plan before moving a single grid or starting any station.
    // This is also why we cannot put the placement in a separate StationPostInit handler.
    private void PlaceStationGrids(PostGameMapLoad ev, Dictionary<string, List<EntityUid>> groups)
    {
        var configured = new List<(string Id, (Vector2 Position, float Radius) Placement, List<EntityUid> Grids)>();
        foreach (var (id, grids) in groups)
        {
            if (ev.GameMap.Stations.TryGetValue(id, out var config) &&
                TryResolveStationPlacement(config, ProtoMan, Factory, ev.PlacementOverride, out var placement))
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

        // The placement order is stable even if the loader returns its grid HashSet in a
        // different order. Station registration itself retains its existing order.
        configured.Sort((a, b) => StringComparer.Ordinal.Compare(a.Id, b.Id));

        var connections = GetStationPlacementConnections();
        // Legacy event callers do not have a pre-load identity snapshot. Only the loader-supplied
        // grid set is known to belong to this operation, so never follow an unknown outside grid.
        var loadedGrids = ev.ExistingGrids == null ? new HashSet<EntityUid>(ev.Grids) : null;
        var positions = new Dictionary<EntityUid, Vector2>();
        var occupied = new Dictionary<EntityUid, Box2>();
        foreach (var grid in Map.GetAllGrids(ev.Map))
        {
            // The map entity itself may be planetary terrain, not another station.
            if (HasComp<MapComponent>(grid.Owner))
                continue;

            var (worldPos, worldRot) = _placementTransforms.GetWorldPositionRotation(grid.Owner);
            var bounds = PlacementWorldBounds(grid.Comp.LocalAABB, worldPos, worldRot);
            if (!FiniteBounds(bounds))
                throw new InvalidOperationException($"Cannot position stations: invalid bounds of existing grid {grid.Owner}.");

            occupied.Add(grid.Owner, bounds);
        }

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
                    !TryComp(grid, out TransformComponent? xform) ||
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

            // Simulate the eventual move order: a group must not be placed onto another
            // group's still-existing source footprint or previously selected destination.
            foreach (var grid in group)
                occupied.Remove(grid);

            var origin = Transform(primary).LocalPosition;
            var target = SampleStationPosition(placement.Position, placement.Radius, Random);
            var proposed = BuildPlacement(id, group, origin, target);
            if (Overlaps(proposed, occupied.Values))
            {
                var moving = new List<Box2>(proposed.Count);
                foreach (var grid in proposed)
                    moving.Add(grid.Bounds);

                bool CanPlace(Vector2 candidate)
                {
                    try
                    {
                        return !Overlaps(BuildPlacement(id, group, origin, candidate), occupied.Values);
                    }
                    catch (InvalidOperationException)
                    {
                        // This candidate cannot preserve grid geometry at the float precision.
                        return false;
                    }
                }

                if (!StationPlacementSearch.TryFind(target, placement.Position, placement.Radius,
                        moving, occupied.Values, CanPlace, out var alternative))
                {
                    throw new InvalidOperationException($"Cannot position station {id}: no safe grid placement found.");
                }

                proposed = BuildPlacement(id, group, origin, alternative);
                var delta = new Vector2(alternative.X - placement.Position.X, alternative.Y - placement.Position.Y);
                var within = (double) delta.X * delta.X + (double) delta.Y * delta.Y <=
                    (double) placement.Radius * placement.Radius;
                Log.Info($"Station {id}: requested placement {target} occupied, placing at {alternative}" +
                    (within ? " inside scatter." : " outside the requested scatter after bounded search."));
            }

            foreach (var grid in proposed)
            {
                if (!positions.TryAdd(grid.Uid, grid.Position))
                    throw new InvalidOperationException($"Cannot position station {id}: conflicting placement for grid {grid.Uid}.");

                occupied.Add(grid.Uid, grid.Bounds);
            }
        }

        // All member grids are map children. Moving their roots carries their contents, not unrelated map entities.
        // No physics update takes place between these moves; existing welds retain their local anchors.
        foreach (var (grid, position) in positions)
            _placementTransforms.SetLocalPosition(grid, position);
    }

    private readonly record struct PlacedGrid(EntityUid Uid, Vector2 Position, Box2 Bounds);

    private List<PlacedGrid> BuildPlacement(string id, HashSet<EntityUid> group, Vector2 origin, Vector2 target)
    {
        var result = new List<PlacedGrid>(group.Count);
        foreach (var grid in group)
        {
            var xform = Transform(grid);
            var pos = xform.LocalPosition;
            // Keep the relative offset separate: the primary must land at target, even on a large map.
            var destination = new Vector2((float) (target.X + ((double) pos.X - origin.X)),
                (float) (target.Y + ((double) pos.Y - origin.Y)));
            if (!float.IsFinite(destination.X) || !float.IsFinite(destination.Y))
                throw new InvalidOperationException($"Positioning station {id} would overflow the map coordinates.");

            if (pos != destination && pos.EqualsApprox(destination))
            {
                throw new InvalidOperationException(
                    $"Cannot position station {id}: movement of grid {grid} is below transform precision.");
            }

            // Two grids may round in opposite directions, so reserve half the physics tolerance
            // per grid. Never move a connected group into coordinates that distort the offsets.
            var errorX = ((double) destination.X - target.X) - ((double) pos.X - origin.X);
            var errorY = ((double) destination.Y - target.Y) - ((double) pos.Y - origin.Y);
            const double tolerance = PhysicsConstants.LinearSlop / 2.0;
            if (errorX * errorX + errorY * errorY > tolerance * tolerance)
                throw new InvalidOperationException($"Cannot position station {id}: map coordinate precision would distort grid {grid}.");

            var local = Comp<MapGridComponent>(grid).LocalAABB;
            // Grid roots are map children. Match the private engine spatial proxy's
            // Box2Rotated arithmetic AND world-matrix bounds to account for float differences.
            var bounds = PlacementWorldBounds(local, destination, xform.LocalRotation);
            if (!FiniteBounds(bounds) || bounds.Width < local.Width && bounds.Width == 0 ||
                bounds.Height < local.Height && bounds.Height == 0)
            {
                throw new InvalidOperationException($"Cannot position station {id}: invalid or collapsed grid bounds for {grid}.");
            }

            result.Add(new PlacedGrid(grid, destination, bounds));
        }

        return result;
    }

    internal static bool FiniteBounds(Box2 box)
    {
        return float.IsFinite(box.Left) && float.IsFinite(box.Right) &&
            float.IsFinite(box.Bottom) && float.IsFinite(box.Top) &&
            float.IsFinite(box.Width) && float.IsFinite(box.Height) &&
            box.Left <= box.Right && box.Bottom <= box.Top;
    }

    internal static Box2 PlacementWorldBounds(Box2 local, Vector2 position, Angle angle)
    {
        // SharedMapSystem.GetWorldAABB uses the first expression. Some gameplay systems use
        // the second. Conservatively cover both without relying on equivalent float rounding.
        var proxy = new Box2Rotated(local.Translated(position), angle, position).CalcBoundingBox();
        var matrix = Matrix3Helpers.CreateTransform(position, angle).TransformBox(local);
        return proxy.Union(matrix);
    }

    internal static bool PlacementIntersects(Box2 a, Box2 b)
    {
        const double clearance = PhysicsConstants.LinearSlop;
        return a.Left <= (double) b.Right + clearance && a.Right >= (double) b.Left - clearance &&
            a.Bottom <= (double) b.Top + clearance && a.Top >= (double) b.Bottom - clearance;
    }

    private static bool Overlaps(List<PlacedGrid> moving, IReadOnlyCollection<Box2> occupied)
    {
        foreach (var grid in moving)
        {
            foreach (var obstacle in occupied)
            {
                if (PlacementIntersects(grid.Bounds, obstacle))
                    return true;
            }
        }

        return false;
    }

    // Docking state is restored during ComponentStartup; initialized map merges may already have
    // created additional grid fills. Build an undirected graph from real dock endpoints and joints,
    // including the case where a joint connects bodies on different grids.
    private Dictionary<EntityUid, HashSet<EntityUid>> GetStationPlacementConnections()
    {
        var connections = new Dictionary<EntityUid, HashSet<EntityUid>>();

        EntityUid Root(EntityUid uid)
        {
            return TryComp(uid, out TransformComponent? transform) ? transform.GridUid ?? uid : uid;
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

using Content.Server.Station.Systems;
using Content.Shared.Maps;
using Robust.Shared.Map.Components;

namespace Content.Server.GameTicking;

public sealed partial class ServerGameTicker
{
    // MapInit can create and dock extra grids during an initialized merge, before PostGameMapLoad.
    // The returned loader grid list does not include them. A snapshot distinguishes these new grids
    // from existing external grids, even if an initialization handler moves a pre-existing grid here.
    private HashSet<EntityUid>? CaptureStationPlacementExistingGrids(GameMapPrototype prototype, bool force = false)
    {
        if (!force)
        {
            foreach (var config in prototype.Stations.Values)
            {
                if (ServerStationSystem.TryGetStationPlacement(config, ProtoMan, Factory, out _))
                {
                    force = true;
                    break;
                }
            }

            if (!force)
                return null;
        }

        var existing = new HashSet<EntityUid>();
        var query = AllEntityQuery<MapGridComponent>();
        while (query.MoveNext(out var uid, out _))
            existing.Add(uid);

        return existing;
    }
}

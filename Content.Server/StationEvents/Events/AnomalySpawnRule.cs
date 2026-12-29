using Content.Server.Anomaly;
using Content.Server.StationEvents.Components;
using Content.Shared.GameTicking.Components;
using Content.Shared.Station.Components;
using Content.Shared.StationEvents.Components;
using Content.Shared.StationEvents.Events;

namespace Content.Server.StationEvents.Events;

/// <summary>
/// Handler for events spawning an anomaly on station.
/// </summary>
/// <seealso cref="AnomalySpawnRuleComponent"/>
public sealed partial class AnomalySpawnRule : StationEventSystem<AnomalySpawnRuleComponent>
{
    [Dependency] private ServerAnomalySystem _anomaly = default!;

    protected override void Added(Entity<AnomalySpawnRuleComponent, GameRuleComponent> ent, ref GameRuleAddedEvent args)
    {
        if (!HasComp<StationEventComponent>(ent)) // rat-edit
            return;

        var str = Loc.GetString("anomaly-spawn-event-announcement",
            ("sighting", Loc.GetString($"anomaly-spawn-sighting-{RobustRandom.Next(1, 6)}")));
        AnnounceAdded(ent, ref args, str); // rat-edit
    }

    protected override void Started(Entity<AnomalySpawnRuleComponent, GameRuleComponent> ent, ref GameRuleStartedEvent args)
    {
        base.Started(ent, ref args);

        if (!Station.TryGetRandomStation<StationEventEligibleComponent>(out var chosenStation))
            return;

        if (!TryComp<StationDataComponent>(chosenStation, out var stationData))
            return;

        var grid = Station.GetLargestGrid((chosenStation.Value, stationData));

        if (grid is null)
            return;

        var amountToSpawn = ent.Comp1.AmountToSpawn.Next(RobustRandom);
        for (var i = 0; i < amountToSpawn; i++)
        {
            _anomaly.SpawnOnRandomGridLocation(grid.Value, ent.Comp1.AnomalySpawnerPrototype);
        }
    }
}

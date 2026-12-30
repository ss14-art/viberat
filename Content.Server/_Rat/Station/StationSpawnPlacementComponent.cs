using System.Numerics;
using Content.Server.Station.Systems;
using Robust.Shared.Serialization;

namespace Content.Server._Rat.Station;

/// <summary>
/// Optional absolute placement for a mapped station. Put this on its station entity
/// prototype, or in one station's component overrides in a gameMap prototype.
/// </summary>
[RegisterComponent, Access(typeof(ServerStationSystem))]
public sealed partial class StationSpawnPlacementComponent : Component, ISerializationHooks
{
    /// <summary>
    /// Map-space position of the primary station grid's transform origin.
    /// The primary grid has the largest local bounding-box area; ties use the lowest grid UID.
    /// </summary>
    [DataField(required: true)]
    public Vector2 Position;

    /// <summary>
    /// Optional scatter radius in map units. Zero requests Position without random displacement if free.
    /// An occupied position is relocated to clear grid bounds, within the disc where possible.
    /// Other station grids keep their original offsets from that grid and their rotations.
    /// </summary>
    [DataField]
    public float Radius;

    void ISerializationHooks.AfterDeserialization()
    {
        if (!float.IsFinite(Position.X) || !float.IsFinite(Position.Y))
            throw new ArgumentOutOfRangeException(nameof(Position), Position, "Station coordinates must be finite.");

        if (!float.IsFinite(Radius) || Radius < 0 ||
            Math.Abs((double) Position.X) + Radius > float.MaxValue ||
            Math.Abs((double) Position.Y) + Radius > float.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(Radius), Radius,
                "Station radius must be finite and non-negative, and the disc must fit in map coordinates.");
        }
    }
}

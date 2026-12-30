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
        ValidatePlacement(Position, Radius);
    }

    internal static void ValidatePlacement(Vector2 position, float radius)
    {
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y))
            throw new ArgumentOutOfRangeException(nameof(position), position, "Station coordinates must be finite.");

        if (!float.IsFinite(radius) || radius < 0 ||
            Math.Abs((double) position.X) + radius > float.MaxValue ||
            Math.Abs((double) position.Y) + radius > float.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius,
                "Station radius must be finite and non-negative, and the disc must fit in map coordinates.");
        }
    }
}

/// <summary>
/// One-load, server-only override. Never modifies the shared gameMap or its entity prototypes.
/// </summary>
internal readonly record struct StationPlacementOverride(Vector2? Position, float? Radius);

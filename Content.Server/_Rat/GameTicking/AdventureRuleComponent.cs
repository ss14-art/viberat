using System.Numerics;
using Content.Server._Rat.Station;
using Content.Shared.Maps;
using Robust.Shared.Prototypes;

namespace Content.Server._Rat.GameTicking;

/// <summary>
/// Loads a sector of existing game maps in the ordinary round-start DefaultMap.
/// Intended for use on an opt-in gamePreset rule, before lobby map preload.
/// </summary>
[RegisterComponent, Access(typeof(AdventureRuleSystem))]
public sealed partial class AdventureRuleComponent : Component
{
    /// <summary>
    /// Maps to load into the shared sector, keyed by unique entry names.
    /// Each gameMap ID must appear exactly once, including the normally selected primary map.
    /// These maps also provide primary-map candidates; a preset's optional supportedMaps can
    /// restrict that list further.
    /// </summary>
    [DataField("gameMapsByID", required: true)]
    public Dictionary<string, AdventureMap> GameMapsById = new();

    internal bool Loaded;
}

/// <summary>
/// Rule-local parameters for one existing gameMap; no new gameMap prototypes are needed.
/// </summary>
[DataDefinition]
public sealed partial class AdventureMap
{
    /// <summary>
    /// ID of an existing gameMap prototype to load into the sector, not a map file path.
    /// </summary>
    [DataField("gameMapID", required: true)]
    public ProtoId<GameMapPrototype> GameMapId;

    /// <summary>
    /// Requested station spawn center X coordinate in map units.
    /// Must be specified together with PosY; when both are omitted, use the station's configured position.
    /// </summary>
    [DataField]
    public float? PosX;

    /// <summary>
    /// Requested station spawn center Y coordinate in map units.
    /// Must be specified together with PosX; when both are omitted, use the station's configured position.
    /// </summary>
    [DataField]
    public float? PosY;

    /// <summary>
    /// Optional non-negative scatter radius in map units. Zero requests the center if it is free.
    /// If omitted with explicit coordinates, defaults to zero; otherwise inherits the station's radius.
    /// </summary>
    [DataField]
    public float? Radius;

    /// <summary>
    /// Optional initial loader coordinates for unusual sector layouts. The station's requested
    /// final coordinates are PosX/PosY. By default the normal gameMap loader offset is kept.
    /// </summary>
    [DataField]
    public Vector2? LoadOffset;
}

internal readonly record struct AdventureLoad(GameMapPrototype Map, StationPlacementOverride Placement, Vector2? LoadOffset);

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
    [DataField("gameMapsByID", required: true)]
    public Dictionary<string, AdventureMap> GameMapsById = new();

    internal bool Loaded;
}

/// <summary>Rule-local parameters for one existing gameMap; no new gameMap prototypes needed.</summary>
[DataDefinition]
public sealed partial class AdventureMap
{
    [DataField("gameMapID", required: true)]
    public ProtoId<GameMapPrototype> GameMapId;

    [DataField]
    public float? PosX;

    [DataField]
    public float? PosY;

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

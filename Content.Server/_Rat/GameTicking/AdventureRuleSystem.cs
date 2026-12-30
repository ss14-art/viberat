using System.Linq;
using System.Numerics;
using Content.Server.GameTicking;
using Content.Server.Chat.Managers;
using Content.Server.Station.Components;
using Content.Server.Station.Systems;
using Content.Server._Rat.Station;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Components;
using Content.Shared.Maps;
using Content.Shared.Station.Components;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;

namespace Content.Server._Rat.GameTicking;

/// <summary>
/// Composes one shared sector after the ordinary loading-maps event and before any game rules
/// start. The normal preset lifecycle and map selection remain authoritative.
/// </summary>
public sealed partial class AdventureRuleSystem : EntitySystem
{
    [Dependency] private ServerGameTicker _ticker = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private ServerStationSystem _stations = default!;
    [Dependency] private IChatManager _chat = default!;

    private bool _pausedLobby;

    public override void Initialize()
    {
        base.Initialize();
        // This rule has no active-tick or round-end work. Listen to the same rule-start
        // lifecycle event directly, without the generic GameRuleSystem's per-tick query.
        SubscribeLocalEvent<AdventureRuleComponent, GameRuleStartedEvent>(OnGameRuleStarted);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    /// <summary>
    /// Called once by the normal map-loading flow, after all LoadingMapsEvent subscribers
    /// have finished. Returns false when no Adventure rule is present; otherwise the caller
    /// must either publish the completed owned MapId or stop after a reported failure.
    /// </summary>
    internal bool TryLoadSector(GameMapPrototype primary, IReadOnlyList<GameMapPrototype> requested, out MapId mapId)
    {
        mapId = MapId.Nullspace;
        var rules = _ticker.GetAddedGameRules<AdventureRuleComponent>().ToArray();
        if (rules.Length == 0)
            return false;

        var oldStations = _stations.GetStations().Select(station => station.Owner).ToHashSet();
        var oldMaps = _map.GetAllMapIds().ToHashSet();
        try
        {
            if (rules.Length != 1)
                throw new InvalidOperationException("Only one AdventureRule may prepare the round's sector.");

            if (requested.Count != 1 || requested[0].ID != primary.ID)
                throw new InvalidOperationException("AdventureRule cannot discard maps requested by another rule or replace an unrelated primary map.");

            // Validate the actual requested primary object (it may be a same-ID persistence map).
            var plan = Prepare(requested[0], rules[0].Comp);
            if (_ticker.Preset?.MapPool != null && _ticker.GetAdventurePrimaryCandidates() == null)
                throw new InvalidOperationException("AdventureRule has no primary map in the preset's supportedMaps.");

            // The first entry is the ordinary selected primary map, so load its actual map
            // entity (lighting/parallax/etc.) rather than create a generic empty space map.
            var main = plan[0];
            var mainGrids = _ticker.LoadGameMap(main.Map, out mapId, null, null, main.LoadOffset, null, main.Placement);
            VerifyLoadedMap(main.Map, mapId, mainGrids);

            // Additional maps share the primary world's environment. The ordinary map merge
            // still creates all station grids and applies the same one-load placement override.
            for (var i = 1; i < plan.Count; i++)
            {
                var entry = plan[i];
                var grids = _ticker.MergeGameMap(entry.Map, mapId, null, null, entry.LoadOffset, null, entry.Placement);
                VerifyLoadedMap(entry.Map, mapId, grids);
            }

            rules[0].Comp.Loaded = true;
        }
        catch (Exception exception)
        {
            // The load is synchronous: new stations and map IDs are resources created by this
            // attempted sector, including any map left by a malformed secondary file. The
            // snapshot protects every pre-existing map requested by other game rules.
            foreach (var station in _stations.GetStations())
            {
                if (!oldStations.Contains(station.Owner))
                    Del(station.Owner);
            }

            foreach (var created in _map.GetAllMapIds().ToArray())
            {
                if (!oldMaps.Contains(created) && _map.MapExists(created))
                    _map.DeleteMap(created);
            }

            mapId = MapId.Nullspace;
            Fail(exception);
        }

        return true;
    }

    private void VerifyLoadedMap(GameMapPrototype prototype, MapId mapId, IReadOnlyList<EntityUid> grids)
    {
        if (!_map.MapExists(mapId) || _map.IsInitialized(mapId) || HasComp<MapGridComponent>(_map.GetMap(mapId)))
            throw new InvalidOperationException($"AdventureRule map {prototype.ID} did not load into an uninitialized space map.");

        var initialized = new HashSet<string>(StringComparer.Ordinal);
        foreach (var grid in grids)
        {
            if (!TryComp(grid, out TransformComponent? xform) || xform.MapID != mapId)
                throw new InvalidOperationException($"AdventureRule map {prototype.ID} returned a grid outside its sector.");

            if (!TryComp<BecomesStationComponent>(grid, out var tag))
                continue;

            if (!prototype.Stations.ContainsKey(tag.Id) || _stations.GetOwningStation(grid) == null)
                throw new InvalidOperationException($"AdventureRule did not initialize {prototype.ID}/{tag.Id}.");

            initialized.Add(tag.Id);
        }

        if (!initialized.SetEquals(prototype.Stations.Keys))
            throw new InvalidOperationException($"AdventureRule map {prototype.ID} did not initialize every configured station.");
    }

    private List<AdventureLoad> Prepare(GameMapPrototype primary, AdventureRuleComponent rule)
    {
        if (rule.GameMapsById.Count == 0)
            throw new InvalidOperationException("AdventureRule needs at least one gameMapID.");

        var maps = new HashSet<string>(StringComparer.Ordinal);
        AdventureLoad? selected = null;
        var additional = new List<AdventureLoad>();

        // Dictionary keys distinguish entries, and sorted ordering is deterministic.
        foreach (var (key, entry) in rule.GameMapsById.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            var proto = entry.GameMapId.Id == primary.ID ? primary : ProtoMan.Index(entry.GameMapId);
            if (!maps.Add(proto.ID))
                throw new InvalidOperationException($"AdventureRule repeats gameMapID {proto.ID}.");

            if (entry.PosX.HasValue != entry.PosY.HasValue)
                throw new InvalidOperationException($"AdventureRule entry {key} must specify both posX and posY or neither.");

            Vector2? position = entry.PosX is { } x && entry.PosY is { } y ? new Vector2(x, y) : null;
            var placement = new StationPlacementOverride(position, entry.Radius);
            if (proto.Stations.Count == 0)
                throw new InvalidOperationException($"AdventureRule map {proto.ID} has no configured stations.");

            foreach (var (id, config) in proto.Stations)
            {
                if (!ServerStationSystem.TryResolveStationPlacement(config, ProtoMan, Factory, placement, out _))
                    throw new InvalidOperationException($"AdventureRule map {proto.ID}/{id} needs rule coordinates or StationSpawnPlacement defaults.");

                // A biome station could turn the shared space map into a planetary map during StationPostInit.
                if (config.StationComponentOverrides.TryGetComponent<StationBiomeComponent>(Factory, out _) ||
                    ProtoMan.Index(config.StationPrototype).TryComp<StationBiomeComponent>(out _, Factory))
                    throw new InvalidOperationException($"AdventureRule map {proto.ID}/{id} is a planetary station.");
            }

            if (entry.LoadOffset is { } offset &&
                (!float.IsFinite(offset.X) || !float.IsFinite(offset.Y) ||
                 MathF.Abs(offset.X) > 8192 || MathF.Abs(offset.Y) > 8192))
                throw new InvalidOperationException($"AdventureRule entry {key} needs a finite initial offset within ±8192 per axis.");

            if (entry.LoadOffset == null && (!float.IsFinite(proto.MaxRandomOffset) ||
                proto.MaxRandomOffset < 0 || proto.MaxRandomOffset > 8192))
            {
                throw new InvalidOperationException($"AdventureRule map {proto.ID} has an unsafe default random loader offset.");
            }

            var load = new AdventureLoad(proto, placement, entry.LoadOffset);
            if (proto.ID == primary.ID)
                selected = load;
            else
                additional.Add(load);
        }

        if (selected == null)
            throw new InvalidOperationException($"AdventureRule must include the normally selected primary map {primary.ID}.");

        // Preserve the usual primary map's identity and load it first exactly once.
        return [selected.Value, .. additional];
    }

    private void OnGameRuleStarted(Entity<AdventureRuleComponent> rule, ref GameRuleStartedEvent args)
    {
        // All stations must exist before ANY rule starts, including rules with earlier start
        // handlers. Do not rely on an ECS query or YAML rule ordering to create the sector.
        if (rule.Comp.Loaded || _ticker.AdventureSectorLoadFailed)
            return;

        if (_ticker.RunLevel != GameRunLevel.PreRoundLobby)
        {
            Log.Warning("AdventureRule must be selected through a game preset before map preload.");
            _ticker.EndGameRule((rule.Owner, args.Rule.Comp));
            return;
        }

        Fail(new InvalidOperationException("AdventureRule must be selected before the round's map preload."));
    }

    private void Fail(Exception exception)
    {
        if (_ticker.AdventureSectorLoadFailed)
            return;

        _ticker.AdventureSectorLoadFailed = true;
        _pausedLobby = _ticker.PauseStart();
        Log.Error($"AdventureRule could not load the sector: {exception}");
        _chat.SendAdminAnnouncement(Loc.GetString("adventure-rule-sector-load-failed"));
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        _ticker.AdventureSectorLoadFailed = false;
        if (_pausedLobby)
            _ticker.PauseStart(false);

        _pausedLobby = false;
    }
}

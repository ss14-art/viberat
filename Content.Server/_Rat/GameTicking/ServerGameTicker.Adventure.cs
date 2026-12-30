using Content.Server._Rat.GameTicking;
using Content.Shared.Maps;
using Robust.Shared.Prototypes;

namespace Content.Server.GameTicking;

public sealed partial class ServerGameTicker
{
    // A failed opted-in Adventure rule pauses the current lobby until the normal round restart.
    // These guards only run at round flow boundaries; no game-map selection is changed here.
    internal bool AdventureSectorLoadFailed { get; set; }

    /// <summary>
    /// Primary-map candidates from the preset's single AdventureRule prototype, before any
    /// rules have been instantiated. An explicit supportedMaps pool may further restrict them.
    /// Invalid rule definitions fall through to ordinary selection; sector preflight reports
    /// their error once rather than breaking lobby initialization or map voting.
    /// </summary>
    internal List<GameMapPrototype>? GetAdventurePrimaryCandidates()
    {
        if (Preset == null)
            return null;

        AdventureRuleComponent? adventure = null;
        foreach (var id in Preset.Rules)
        {
            if (IsIgnored(id) || !ProtoMan.TryIndex(id, out var prototype) ||
                !prototype.TryComp<AdventureRuleComponent>(out var rule, Factory))
                continue;

            if (adventure != null)
                return null;

            adventure = rule;
        }

        if (adventure == null || adventure.GameMapsById.Count == 0)
            return null;

        GameMapPoolPrototype? pool = null;
        if (Preset.MapPool is { } poolId && !ProtoMan.TryIndex(poolId, out pool))
            return null;

        var seen = new HashSet<ProtoId<GameMapPrototype>>();
        var candidates = new List<GameMapPrototype>();
        foreach (var entry in adventure.GameMapsById.Values)
        {
            if (!seen.Add(entry.GameMapId) || !ProtoMan.TryIndex(entry.GameMapId, out var map))
                return null;

            if (pool == null || pool.Maps.Contains(entry.GameMapId))
                candidates.Add(map);
        }

        if (candidates.Count == 0)
            return null;

        candidates.Sort((a, b) => StringComparer.Ordinal.Compare(a.ID, b.ID));
        return candidates;
    }

    private bool AbortFailedAdventureRound()
    {
        if (!AdventureSectorLoadFailed)
            return false;

        ReplayEndRound();
        _startingRound = false;
        return true;
    }
}

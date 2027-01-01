using System.Linq;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared.Humanoid.Markings;

public sealed partial class MarkingManager
{
    public static readonly ProtoId<MarkingsGroupPrototype> CustomGroup = "CustomSpecies";
    private static readonly ProtoId<MarkingsGroupPrototype> MothGroup = "Moth";
    private HashSet<ProtoId<MarkingsGroupPrototype>>? _playableGroups;

    /// <summary>
    /// Returns true when the marking is a moth wing sharing the <see cref="HumanoidVisualLayers.Tail"/> layer.
    /// </summary>
    public static bool IsWing(MarkingPrototype prototype) =>
        prototype.BodyPart == HumanoidVisualLayers.Tail && prototype.GroupWhitelist?.Contains(MothGroup) == true;

    private bool CanCustomize(MarkingsGroupPrototype group, Sex sex, MarkingPrototype prototype)
    {
        _playableGroups ??= _prototype.EnumeratePrototypes<SpeciesPrototype>()
            .Where(s => s.RoundStart)
            .SelectMany(s => GetMarkingData(s.ID).Values)
            .Select(data => data.Group)
            .ToHashSet();
        return group.Limits.ContainsKey(prototype.BodyPart) &&
            (prototype.SexRestriction == null || prototype.SexRestriction == sex) &&
            (prototype.GroupWhitelist == null || prototype.GroupWhitelist.Any(_playableGroups.Contains));
    }

    /// <summary>
    /// Rebuilds custom markings using real organ layers, validating eligibility, deduplicating entries,
    /// allowing at most one tail and one wing on the shared tail layer, and clamping colors.
    /// </summary>
    public Dictionary<HumanoidVisualLayers, List<Marking>> CleanCustomMarkings(
        Dictionary<HumanoidVisualLayers, List<Marking>> source, HashSet<HumanoidVisualLayers> layers, Sex sex)
    {
        var result = new Dictionary<HumanoidVisualLayers, List<Marking>>();
        foreach (var layer in layers)
        {
            if (!source.TryGetValue(layer, out var input))
                continue;

            var seen = new HashSet<ProtoId<MarkingPrototype>>();
            var clean = new List<Marking>();
            var tailTypes = new HashSet<bool>();
            foreach (var marking in input)
            {
                if (!TryGetMarking(marking, out var item) || item.BodyPart != layer ||
                    !CanBeApplied(CustomGroup, sex, item) || !seen.Add(marking.MarkingId))
                    continue;

                // Moth wings and tails share the same drawing layer.
                if (layer == HumanoidVisualLayers.Tail && !tailTypes.Add(IsWing(item)))
                    continue;

                clean.Add(new Marking(item.ID, marking.MarkingColors.Take(item.GetColorCount())
                    .Select(HumanoidCharacterAppearance.ClampColor)));
            }

            result[layer] = clean;
        }

        return result;
    }
}

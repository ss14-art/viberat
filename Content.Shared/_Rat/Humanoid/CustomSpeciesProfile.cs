using System.Linq;
using Content.Shared.Body;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared.Humanoid;

/// <summary>
/// Optional cosmetic overrides. Species remains the sole source of physiology and job restrictions.
/// </summary>
[DataDefinition, Serializable, NetSerializable]
public sealed partial class CustomSpeciesProfile
{
    public const int NameLimit = 32;
    public const int MinSize = 80;
    public const int MaxSize = 120;

    /// <summary>
    /// Horizontal sprite scale in percent (clamped to 80-120%). Old profiles retain the base proportions.
    /// </summary>
    [DataField]
    public int Width = 100;

    /// <summary>
    /// Vertical sprite scale in percent (clamped to 80-120%), independent of collision geometry.
    /// </summary>
    [DataField]
    public int Height = 100;

    /// <summary>
    /// Display name after validation. Empty names use the localized base species.
    /// </summary>
    [DataField]
    public string Name = string.Empty;

    /// <summary>
    /// External organ categories mapped to playable donor species. Missing slots use the original body.
    /// </summary>
    [DataField]
    public Dictionary<ProtoId<OrganCategoryPrototype>, ProtoId<SpeciesPrototype>> Parts = new();

    private static readonly HashSet<ProtoId<OrganCategoryPrototype>> ExternalSlots =
    [
        "Head", "Torso", "Eyes",
        "ArmLeft", "ArmRight", "HandLeft", "HandRight",
        "LegLeft", "LegRight", "FootLeft", "FootRight",
    ];

    /// <summary>
    /// Returns a deep copy of this custom species configuration.
    /// </summary>
    public CustomSpeciesProfile Clone() => new() { Name = Name, Parts = new(Parts), Width = Width, Height = Height };

    /// <summary>
    /// Checks value equality against another custom species configuration, including name, proportions, and parts.
    /// </summary>
    public bool Matches(CustomSpeciesProfile? other) =>
        other != null && Width == other.Width && Height == other.Height && Name == other.Name && Parts.Count == other.Parts.Count &&
        Parts.All(p => other.Parts.TryGetValue(p.Key, out var value) && value == p.Value);

    /// <summary>
    /// Trims, collapses repeated spaces, and validates allowed characters and length for a custom species name.
    /// Returns an empty string when the input is blank or invalid.
    /// </summary>
    public static string NormalizeName(string? input)
    {
        if (string.IsNullOrWhiteSpace(input) || input.Length > 128)
            return string.Empty;

        var name = string.Join(" ", input.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (name.Length > NameLimit || !name.Any(char.IsLetter))
            return string.Empty;

        foreach (var c in name)
        {
            if (c is not (>= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= 'А' and <= 'я'
                or 'ё' or 'Ё' or ' ' or '-' or '\''))
                return string.Empty;
        }

        return name;
    }

    /// <summary>
    /// Returns true if the given organ category is an external visual slot supported by the custom species builder.
    /// </summary>
    public static bool IsExternal(ProtoId<OrganCategoryPrototype> slot) => ExternalSlots.Contains(slot);

    /// <summary>
    /// Clamps proportions, normalizes the custom name, and removes any invalid or redundant donor part overrides.
    /// </summary>
    public void Validate(ProtoId<SpeciesPrototype> species, IPrototypeManager prototypes, MarkingManager markings)
    {
        Width = Math.Clamp(Width, MinSize, MaxSize);
        Height = Math.Clamp(Height, MinSize, MaxSize);
        Name = NormalizeName(Name);
        var organs = markings.GetOrgans(species);
        foreach (var (slot, donor) in Parts.ToArray())
        {
            if (!IsExternal(slot) || !organs.ContainsKey(slot) || donor == species ||
                !prototypes.TryIndex(donor, out var source) || !source.RoundStart ||
                !markings.GetOrgans(donor).ContainsKey(slot))
                Parts.Remove(slot);
        }
    }
}

using System.Linq;
using Content.Shared.Traits;
using Robust.Shared.Prototypes;

namespace Content.Shared.Humanoid;

/// <summary>
/// Point-buy settings for the constructor. Original trait categories keep their independent limits.
/// </summary>
[Prototype]
public sealed partial class CustomSpeciesBudgetPrototype : IPrototype
{
    public static readonly ProtoId<CustomSpeciesBudgetPrototype> Default = "CustomSpecies";

    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Starting balance before advantages and drawbacks.
    /// </summary>
    [DataField(required: true)]
    public int Points;

    /// <summary>
    /// Maximum credit granted for all applicable drawbacks combined.
    /// </summary>
    [DataField(required: true)]
    public int MaxBonus;

    /// <summary>
    /// Positive values spend points. Negative values grant credit. Missing IDs use TraitPrototype.Cost.
    /// </summary>
    [DataField]
    public Dictionary<ProtoId<TraitPrototype>, int> Costs = new();

    /// <summary>
    /// Returns the point cost of a trait in custom species mode, falling back to <see cref="TraitPrototype.Cost"/>.
    /// </summary>
    public int Cost(TraitPrototype trait) => Costs.GetValueOrDefault(trait.ID, trait.Cost);

    /// <summary>
    /// Computes the remaining point balance for the given traits after capping drawback credits at <see cref="MaxBonus"/>.
    /// </summary>
    public long Balance(IEnumerable<ProtoId<TraitPrototype>> traits, IPrototypeManager prototypes)
    {
        long spent = 0;
        long bonus = 0;
        foreach (var id in traits.Distinct())
        {
            if (!prototypes.TryIndex(id, out var trait))
                continue;

            var cost = Cost(trait);
            if (cost < 0)
                bonus -= cost;
            else
                spent += cost;
        }

        return Points + Math.Min(bonus, MaxBonus) - spent;
    }

    /// <summary>
    /// Mutates <paramref name="traits"/> in place, removing all positive-cost traits if the remaining balance is negative,
    /// and returns the same list.
    /// </summary>
    public List<ProtoId<TraitPrototype>> Affordable(List<ProtoId<TraitPrototype>> traits, IPrototypeManager prototypes)
    {
        if (Balance(traits, prototypes) < 0)
            traits.RemoveAll(id => Cost(prototypes.Index(id)) > 0);

        return traits;
    }
}

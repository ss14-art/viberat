using Content.Client.Lobby.UI.Roles;
using Content.Shared.Humanoid;
using Content.Shared.Traits;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    private static readonly ProtoId<TraitCategoryPrototype> SpeechTraitsCategory = "SpeechTraits";
    private static readonly ProtoId<TraitCategoryPrototype> DisabilitiesCategory = "Disabilities";

    private readonly Dictionary<TraitPreferenceSelector, TraitPrototype> _traitCards = new();

    private void UpdateBudget()
    {
        _traitCards.Clear();
        BudgetLabel.Visible = Profile?.CustomSpecies != null;
        if (Profile?.CustomSpecies == null)
            return;

        var budget = _prototypeManager.Index(CustomSpeciesBudgetPrototype.Default);
        var remaining = budget.Balance(Profile.TraitPreferences, _prototypeManager);
        BudgetLabel.Text = Loc.GetString("custom-species-budget", ("points", remaining),
            ("start", budget.Points), ("cap", budget.MaxBonus));
        BudgetLabel.FontColorOverride = remaining < 0 ? Color.Salmon : Color.LightGreen;
        UpdateSaveButton();
    }

    private int TraitPrice(TraitPrototype trait) => Profile?.CustomSpecies == null
        ? trait.Cost
        : _prototypeManager.Index(CustomSpeciesBudgetPrototype.Default).Cost(trait);

    private bool MatchTrait(TraitPrototype trait)
    {
        var query = TraitSearch.Text.Trim();
        if (!Loc.GetString(trait.Name).Contains(query, StringComparison.CurrentCultureIgnoreCase) &&
            !trait.ID.Contains(query, StringComparison.OrdinalIgnoreCase))
            return false;

        return TraitFilter.SelectedId switch
        {
            1 => Profile?.TraitPreferences.Contains(trait.ID) == true,
            2 => TraitPrice(trait) > 0,
            3 => TraitPrice(trait) < 0,
            4 => TraitPrice(trait) == 0,
            _ => true,
        };
    }

    private void AddTraitCard(TraitPreferenceSelector selector)
    {
        var trait = _traitCards[selector];
        if (!MatchTrait(trait))
            return;

        var row = new BoxContainer { SeparationOverride = 6 };
        var icon = trait.Category == SpeechTraitsCategory
            ? "scream"
            : trait.Category == DisabilitiesCategory
                ? "eyeclose"
                : "manifest";
        var preview = new TextureRect { TexturePath = $"/Textures/Interface/Actions/{icon}.png" };
        if (trait.TraitGear is { } gear && _prototypeManager.TryIndex(gear, out var proto))
            preview.Texture = _sprite.Frame0(proto);
        row.AddChild(preview);
        selector.HorizontalExpand = true;
        if (Profile?.CustomSpecies != null)
        {
            var cost = TraitPrice(trait);
            selector.Checkbox.Text = Loc.GetString(trait.Name);
            row.AddChild(new Label
            {
                Text = $"{-cost:+0;-0;0}",
                FontColorOverride = cost < 0 ? Color.LightGreen : cost > 0 ? Color.Salmon : Color.Gray,
            });
        }
        row.AddChild(selector);
        TraitsList.AddChild(row);
    }
}

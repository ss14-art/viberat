using System.Globalization;
using System.Linq;
using Content.Client.Localizations;
using Content.Shared.Body;
using Content.Shared.Humanoid;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    private const int TabAppearance = 0;
    private const int TabJobs = 1;
    private const int TabAntags = 2;
    private const int TabTraits = 3;
    private const int TabMarkings = 4;
    private const int TabParts = 5;
    private const int TabFlavorText = 6;

    private readonly List<ProtoId<OrganCategoryPrototype>> _slots = new();
    private bool _refreshing;

    internal void DockTools(BoxContainer sidebar)
    {
        RandomizerTools.Orphan();
        ProfileTools.Orphan();
        sidebar.AddChild(RandomizerTools);
        sidebar.AddChild(ProfileTools);
    }

    protected override void Resized()
    {
        base.Resized();
        // Keep the preview at a readable scale. On laptops use the space beneath it for navigation.
        var compact = Width < 1160;
        if (compact == CompactNavigation.Visible)
            return;

        EditorNavigation.Orphan();
        WideNavigation.Visible = !compact;
        CompactNavigation.Visible = compact;
        (compact ? CompactNavigation : WideNavigation).AddChild(EditorNavigation);
    }

    private void InitializeConstructor()
    {
        SpeciesName.IsValid = input => input.Length <= CustomSpeciesProfile.NameLimit;
        SpeciesName.OnFocusExit += _ =>
        {
            if (Profile?.CustomSpecies is { } custom && !SpeciesError.Visible)
                SpeciesName.Text = custom.Name;
        };
        UseCustom.OnToggled += args =>
        {
            if (_refreshing || Profile == null)
                return;

            Profile = Profile.Clone();
            Profile.CustomSpecies = args.Pressed ? new CustomSpeciesProfile() : null;
            Profile.Appearance = HumanoidCharacterAppearance.EnsureValid(Profile.Appearance, Profile.Species,
                Profile.Sex, args.Pressed);
            UpdateSkinColor();
            UpdateMarkings();
            RefreshConstructor();
            RefreshTraits();
            ReloadPreview();
        };
        SpeciesName.OnTextChanged += _ =>
        {
            if (_refreshing || Profile?.CustomSpecies == null)
                return;

            // A saved profile can also be held by the preferences cache.
            Profile = Profile.Clone();
            Profile.CustomSpecies!.Name = CustomSpeciesProfile.NormalizeName(SpeciesName.Text);
            SetDirty();
            UpdateSaveButton();
        };
        SkinPalette.Changed += color =>
        {
            if (Profile?.CustomSpecies == null)
                return;

            Profile = Profile.WithCharacterAppearance(Profile.Appearance.WithSkinColor(color));
            _markingsModel.SetOrganSkinColor(color);
            ReloadProfilePreview();
            SetDirty();
        };
        InitializeBodyControls();
        TraitSearch.OnTextChanged += _ => RefreshTraits();
        TraitFilter.OnItemSelected += args =>
        {
            TraitFilter.SelectId(args.Id);
            RefreshTraits();
        };
        InitializeCatalog();
    }

    protected override void ExitedTree()
    {
        IoCManager.Resolve<DynamicLocalizationManager>().CultureChanged -= OnEditorCulture;
        base.ExitedTree();
    }

    private void OnEditorCulture(CultureInfo previous, CultureInfo current)
    {
        RefreshSpecies();
        RefreshConstructor();
        RefreshTraits();
    }

    internal bool CanSaveDraft => !SaveButton.Disabled;

    private bool CanSaveConstructor()
    {
        SpeciesError.Visible = false;
        if (Profile?.CustomSpecies is not { } custom)
            return true;

        var invalidName = custom.Name == "" && !string.IsNullOrWhiteSpace(SpeciesName.Text);
        var budget = _prototypeManager.Index(CustomSpeciesBudgetPrototype.Default);
        var valid = !invalidName && budget.Balance(Profile.TraitPreferences, _prototypeManager) >= 0;
        SpeciesError.Visible = !valid;
        if (!valid)
            SpeciesError.Text = Loc.GetString(invalidName ? "custom-species-invalid" : "custom-species-over-budget");
        return valid;
    }

    private void RefreshConstructor()
    {
        _refreshing = true;
        var enabled = Profile?.CustomSpecies != null;
        UseCustom.Pressed = enabled;
        SpeciesName.Visible = enabled;
        SpeciesName.Text = Profile?.CustomSpecies?.Name ?? "";
        GeometryHint.Visible = enabled;
        if (!enabled)
            PartItems.RemoveAllChildren();
        _refreshing = false;
        if ((!enabled && TabContainer.CurrentTab == TabParts) || TabContainer.CurrentTab >= TabContainer.ChildCount)
            TabContainer.CurrentTab = TabAppearance;

        EditorNavigation.RemoveAllChildren();
        void Page(int index, string key)
        {
            var button = new Button { Text = Loc.GetString(key), ToggleMode = true, Pressed = TabContainer.CurrentTab == index };
            button.OnPressed += _ =>
            {
                TabContainer.CurrentTab = index;
                RefreshNavigationSelection(button);
                if (index == TabMarkings)
                    ShowCatalog();
                if (index == TabParts)
                    ShowParts();
            };
            EditorNavigation.AddChild(button);
        }

        Page(TabAppearance, "humanoid-profile-editor-appearance-tab");
        if (enabled)
            Page(TabParts, "custom-species-parts");
        Page(TabMarkings, "humanoid-profile-editor-markings-tab");
        Page(TabTraits, "humanoid-profile-editor-traits-tab");
        if (_flavorText != null)
            Page(TabFlavorText, "humanoid-profile-editor-flavortext-tab");
        Page(TabJobs, "humanoid-profile-editor-jobs-tab");
        Page(TabAntags, "humanoid-profile-editor-antags-tab");

        var traitFilter = Math.Max(0, TraitFilter.SelectedId);
        TraitFilter.Clear();
        foreach (var filter in new[] { "all", "selected", "positive", "negative", "neutral" })
            TraitFilter.AddItem(Loc.GetString("custom-species-" + filter));
        TraitFilter.SelectId(traitFilter);

        UpdateCatalogFilters();
        RefreshBodyControls();
        UpdateSaveButton();
    }

    private void RefreshNavigationSelection(Button active)
    {
        foreach (var child in EditorNavigation.Children)
        {
            if (child is Button button)
                button.Pressed = button == active;
        }
    }
}

using System.Linq;
using Content.Shared.Body;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Localization;
using Robust.Shared.Graphics.RSI;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    private sealed record CatalogEntry(ProtoId<OrganCategoryPrototype> Slot, MarkingPrototype Item, string Name)
    {
        public HumanoidVisualLayers Layer => Item.BodyPart;
    }

    private const int TileHeight = 106;
    private const int Columns = 3;
    private readonly List<CatalogEntry> _catalog = new();
    private readonly List<CatalogEntry> _results = new();
    private readonly Dictionary<string, (Button Button, BoxContainer Row)> _categories = new();
    private bool _allowNone;
    private CatalogEntry? _activeMark;
    private string _filter = "all";
    private int _firstRow = -1;
    private int _lastRow = -1;

    private int TileOffset => _allowNone ? 1 : 0;

    private void InitializeCatalog()
    {
        CatalogSearch.OnTextChanged += _ => ShowCatalog();
        OnlySelected.OnToggled += _ => ShowCatalog();
        SourceFilter.OnItemSelected += args =>
        {
            SourceFilter.SelectId(args.Id);
            ShowCatalog();
        };
        AllMarks.OnPressed += _ => SelectCategory("all");
        ClearMark.OnPressed += _ => RemoveCurrent();
        EditMark.OnToggled += _ => ShowMarkingColors();
    }

    private static string Category(MarkingPrototype item) => item.BodyPart switch
    {
        HumanoidVisualLayers.Hair => "hair",
        HumanoidVisualLayers.FacialHair => "face",
        HumanoidVisualLayers.HeadTop or HumanoidVisualLayers.HeadSide or HumanoidVisualLayers.Special => "ears",
        HumanoidVisualLayers.Tail => MarkingManager.IsWing(item) ? "wings" : "tail-only",
        HumanoidVisualLayers.TailOverlay => "tail-only",
        HumanoidVisualLayers.Head or HumanoidVisualLayers.Snout or HumanoidVisualLayers.SnoutCover => "face",
        HumanoidVisualLayers.Eyes or HumanoidVisualLayers.OverEyes => "eyes",
        HumanoidVisualLayers.Chest or HumanoidVisualLayers.Overlay => "body",
        HumanoidVisualLayers.UndergarmentTop or HumanoidVisualLayers.UndergarmentBottom => "underwear",
        _ => "limbs",
    };

    private void UpdateCatalogFilters()
    {
        SourceFilter.Clear();
        SourceFilter.AddItem(Loc.GetString("custom-species-sources"), 0);
        for (var i = 0; i < _species.Count; i++)
            SourceFilter.AddItem(Loc.GetString(_species[i].Name), i + 1);
        SourceFilter.SelectId(0);
        _filter = "all";
        _catalog.Clear();
        _activeMark = null;
        Filters.RemoveAllChildren();
        _categories.Clear();
        CloseColors();
        if (TabContainer.CurrentTab == TabMarkings)
            ShowCatalog();
    }

    private void LoadCatalog()
    {
        var loc = IoCManager.Resolve<ILocalizationManager>();
        foreach (var (slot, data) in _markingsModel.OrganData)
        {
            var group = _prototypeManager.Index(data.Group);
            foreach (var layer in data.Layers)
            {
                if (group.Limits.GetValueOrDefault(layer)?.Limit == 0)
                    continue;

                foreach (var item in _markingManager.MarkingsByLayerAndGroupAndSex(layer, data.Group, Profile!.Sex).Values)
                {
                    if (loc.TryGetString($"marking-{item.ID}", out var name))
                        _catalog.Add(new CatalogEntry(slot, item, name));
                }
            }
        }

        _catalog.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        foreach (var key in new[] { "hair", "ears", "tail-only", "wings", "face", "eyes", "body", "limbs", "underwear" })
        {
            if (!_catalog.Any(entry => Category(entry.Item) == key))
                continue;

            var row = new BoxContainer { SeparationOverride = 3, MinHeight = 34 };
            var button = new Button { Text = Loc.GetString("custom-species-" + key), ToggleMode = true,
                Pressed = _filter == key, HorizontalExpand = true };
            button.OnPressed += _ => SelectCategory(key);
            var prev = new Button { Text = "◀" };
            var next = new Button { Text = "▶" };
            prev.OnPressed += _ => CycleMark(key, -1);
            next.OnPressed += _ => CycleMark(key, 1);
            row.AddChild(button);
            row.AddChild(prev);
            var value = new BoxContainer { HorizontalExpand = true, SizeFlagsStretchRatio = 1.15f };
            row.AddChild(value);
            row.AddChild(next);
            _categories.Add(key, (button, value));
            Filters.AddChild(row);
        }
    }

    private void SelectCategory(string key)
    {
        if (key != _filter)
            CatalogSearch.SetText("", invokeEvent: false);
        _filter = key;
        ShowCatalog();
    }

    private bool Optional(CatalogEntry entry)
    {
        _markingsModel.GetMarkingCounts(entry.Slot, entry.Layer, out var required, out _, out _);
        return !required;
    }

    private void UpdateCategoryRows()
    {
        AllMarks.Pressed = _filter == "all";
        MarkTitle.Text = Loc.GetString("custom-species-" + _filter);
        var selected = _catalog.Where(Selected).ToList();
        foreach (var (key, controls) in _categories)
        {
            controls.Button.Pressed = key == _filter;
            var items = selected.Where(e => Category(e.Item) == key).ToList();
            var current = _activeMark != null && Category(_activeMark.Item) == key ? _activeMark : items.FirstOrDefault();
            var name = current == null ? Loc.GetString("custom-species-none") : ShortName(current);
            controls.Row.RemoveAllChildren();
            controls.Row.AddChild(new TileCaption(name) { HorizontalExpand = true });
            if (items.Count > 1)
                controls.Row.AddChild(new Label { Text = $"+{items.Count - 1}" });
            controls.Row.ToolTip = string.Join("\n", items.Select(e => e.Name));
        }
    }

    private bool Selected(CatalogEntry entry) =>
        _markingsModel.IsMarkingSelected(entry.Slot, entry.Layer, entry.Item.ID);

    private void ShowCatalog()
    {
        if (Profile == null)
            return;

        if (Filters.ChildCount == 0)
            LoadCatalog();

        var query = CatalogSearch.Text.Trim();
        var source = SourceFilter.SelectedId;
        var donor = source > 0 ? _markingManager.GetMarkingData(_species[source - 1].ID) : null;
        _results.Clear();
        foreach (var entry in _catalog)
        {
            if (_filter != "all" && Category(entry.Item) != _filter || OnlySelected.Pressed && !Selected(entry))
                continue;

            if (donor != null && (!donor.TryGetValue(entry.Slot, out var from) ||
                !_markingManager.CanBeApplied(from.Group, Profile.Sex, entry.Item)))
                continue;

            if (entry.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                entry.Item.ID.Contains(query, StringComparison.OrdinalIgnoreCase))
                _results.Add(entry);
        }

        CatalogScroll.VScrollTarget = CatalogScroll.VScroll = 0;
        _allowNone = _filter != "all" && !OnlySelected.Pressed && _catalog
            .Where(e => Category(e.Item) == _filter).All(Optional);
        _activeMark = _results.FirstOrDefault(Selected);
        RefreshSelection();
    }

    private void CloseColors()
    {
        EditMark.Pressed = false;
        ColorScroll.Visible = false;
        MarkColors.RemoveAllChildren();
    }

    private void RefreshSelection()
    {
        CloseColors();
        UpdateCategoryRows();
        OnlySelected.Text = $"{Loc.GetString("custom-species-selected")} ({_catalog.Count(Selected)})";
        ActiveMark.Text = _activeMark?.Name ?? Loc.GetString(_results.Count == 0 ? "custom-species-empty" : "custom-species-none");
        ClearMark.Disabled = true;
        EditMark.Disabled = true;
        if (_activeMark is { } active)
        {
            _markingsModel.GetMarkingCounts(active.Slot, active.Layer, out var required, out var limit, out var count);
            ClearMark.Disabled = required && count <= 1;
            EditMark.Disabled = !_markingsModel.IsMarkingColorCustomizable(active.Slot, active.Layer, active.Item.ID);
            if (limit > 0)
                ActiveMark.Text += $"  {count}/{limit}";
        }
        DrawCatalogWindow(true);
    }

    private void RemoveCurrent()
    {
        if (_activeMark is not { } active || !_markingsModel.TryDeselectMarking(active.Slot, active.Layer, active.Item.ID))
            return;

        if (OnlySelected.Pressed)
            _results.Remove(active);
        _activeMark = _results.FirstOrDefault(Selected);
        RefreshSelection();
    }

    private void SelectMark(CatalogEntry entry)
    {
        if (Selected(entry))
        {
            if (_activeMark == entry && !ClearMark.Disabled)
            {
                RemoveCurrent();
                return;
            }
        }
        else if (!_markingsModel.TrySelectMarking(entry.Slot, entry.Layer, entry.Item.ID))
        {
            RefreshSelection();
            ActiveMark.Text = Loc.GetString("custom-species-full");
            return;
        }
        _activeMark = entry;
        RefreshSelection();
    }

    private void CycleMark(string key, int step)
    {
        if (key != _filter)
            SelectCategory(key);
        if (_results.Count == 0)
            return;

        var index = _activeMark == null ? (step > 0 ? -1 : 0) : _results.IndexOf(_activeMark);
        // Single choices cycle through None. Do not silently erase a stack of painted layers.
        if (_allowNone && _activeMark != null && (index + step < 0 || index + step >= _results.Count) &&
            _catalog.Count(e => Category(e.Item) == key && Selected(e)) == 1)
        {
            RemoveCurrent();
            CatalogScroll.VScrollTarget = 0;
            return;
        }

        var next = _results[(index + step + _results.Count) % _results.Count];
        if (next == _activeMark)
            return;

        // Cycling previews a replacement. Clicking separate tiles still allows stacking markings.
        if (!Selected(next) && _activeMark is { } old && !ClearMark.Disabled &&
            Category(old.Item) == Category(next.Item) &&
            _markingsModel.TryDeselectMarking(old.Slot, old.Layer, old.Item.ID))
        {
            if (!_markingsModel.TrySelectMarking(next.Slot, next.Layer, next.Item.ID))
            {
                _markingsModel.TrySelectMarking(old.Slot, old.Layer, old.Item.ID);
                return;
            }
        }
        SelectMark(next);
        if (_activeMark == next)
            CatalogScroll.VScrollTarget = (_results.IndexOf(next) + TileOffset) / Columns * TileHeight;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        if (TabContainer.CurrentTab == TabMarkings && VisibleInTree)
            DrawCatalogWindow(false);
    }

    // Keep only the viewport and a small overscan in the control tree, even with hundreds of markings.
    private void DrawCatalogWindow(bool force)
    {
        var total = _results.Count + TileOffset;
        var rows = (total + Columns - 1) / Columns;
        var first = Math.Clamp((int)(CatalogScroll.VScroll / TileHeight) - 1, 0, Math.Max(0, rows - 1));
        var last = Math.Min(rows, first + Math.Max(6, (int)Math.Ceiling(CatalogScroll.Height / TileHeight) + 3));
        if (!force && first == _firstRow && last == _lastRow)
            return;

        _firstRow = first;
        _lastRow = last;
        CatalogTop.SetHeight = first * TileHeight;
        CatalogBottom.SetHeight = (rows - last) * TileHeight;
        CatalogItems.RemoveAllChildren();
        for (var i = first * Columns; i < Math.Min(last * Columns, total); i++)
        {
            if (_allowNone && i == 0)
            {
                var none = NoneTile(!_catalog.Any(e => Category(e.Item) == _filter && Selected(e)));
                none.OnPressed += _ =>
                {
                    ClearAccessory(_filter);
                    ShowCatalog();
                };
                CatalogItems.AddChild(none);
                continue;
            }

            var entry = _results[i - TileOffset];
            var tile = MarkTile(entry, TileHeight);
            tile.OnPressed += _ => SelectMark(entry);
            CatalogItems.AddChild(tile);
        }
    }

    private static string ShortName(CatalogEntry entry)
    {
        var category = Loc.GetString("custom-species-" + Category(entry.Item));
        return entry.Name.StartsWith(category + " (", StringComparison.CurrentCultureIgnoreCase) && entry.Name.EndsWith(')')
            ? entry.Name[(category.Length + 2)..^1] : entry.Name;
    }

    private ContainerButton MarkTile(CatalogEntry entry, int height)
    {
        // Some tails have a completely transparent front frame. Wings read best from behind.
        var direction = Category(entry.Item) switch
        {
            "tail-only" => RsiDirection.East,
            "wings" => RsiDirection.North,
            _ => RsiDirection.South,
        };
        var tile = MakeTile(ShortName(entry), entry.Item.Sprites.Select(s => s.Sprite), Selected(entry), height, direction);
        tile.ToolTip = entry.Name;
        return tile;
    }
}

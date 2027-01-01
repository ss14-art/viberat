using System.Linq;
using Robust.Shared.Graphics.RSI;
using Content.Shared.Body;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    private static readonly string[] SlotOrder =
    [
        "Head", "Torso", "Eyes", "ArmLeft", "ArmRight", "HandLeft", "HandRight",
        "LegLeft", "LegRight", "FootLeft", "FootRight",
    ];

    private static readonly string[] Accessories = ["ears", "tail-only", "wings"];
    private readonly HashSet<string> _unlinked = new();
    private ProtoId<OrganCategoryPrototype> _slot = "Head";
    private string? _accessory;

    private void InitializeBodyControls()
    {
        SkinPalette.Expanded += () => EyeColorPicker.Expand(false);
        EyeColorPicker.Expanded += () => SkinPalette.Expand(false);
        foreach (var slider in new[] { BodyWidth, BodyHeight })
        {
            slider.MaxValue = CustomSpeciesProfile.MaxSize;
            slider.MinValue = CustomSpeciesProfile.MinSize;
            slider.Step = 1;
            slider.OnValueChanged += _ => ResizeBody();
        }

        ResetWidth.OnPressed += _ => BodyWidth.Value = 100;
        ResetHeight.OnPressed += _ => BodyHeight.Value = 100;
        PartSearch.OnTextChanged += _ => ShowParts();
        ResetPart.OnPressed += _ =>
        {
            if (_accessory != null)
                SetAccessory(_accessory, null);
            else if (Profile != null)
                SetPart(Profile.Species);
        };
        ResetParts.OnPressed += _ =>
        {
            if (Profile?.CustomSpecies == null)
                return;

            Profile = Profile.Clone();
            Profile.CustomSpecies!.Parts.Clear();
            foreach (var category in Accessories)
                ClearAccessory(category);
            _unlinked.Clear();
            ShowParts();
            ReloadProfilePreview();
        };
    }

    private void ResizeBody()
    {
        if (Profile?.CustomSpecies == null)
            return;

        Profile = Profile.Clone();
        var body = Profile.CustomSpecies!;
        body.Width = (int)BodyWidth.Value;
        body.Height = (int)BodyHeight.Value;
        WidthPercent.Text = $"{body.Width}%";
        HeightPercent.Text = $"{body.Height}%";
        ReloadProfilePreview();
    }

    private void RefreshBodyControls()
    {
        SkinPalette.Expand(false);
        EyeColorPicker.Expand(false);
        Proportions.Visible = Profile?.CustomSpecies != null;
        _accessory = null;
        _slots.Clear();
        _unlinked.Clear();
        if (Profile?.CustomSpecies is not { } body)
            return;

        BodyWidth.SetValueWithoutEvent(body.Width);
        BodyHeight.SetValueWithoutEvent(body.Height);
        WidthPercent.Text = $"{body.Width}%";
        HeightPercent.Text = $"{body.Height}%";
        var organs = _markingManager.GetOrgans(Profile.Species);
        foreach (var id in SlotOrder)
        {
            if (organs.ContainsKey(id))
                _slots.Add(id);
        }

        foreach (var id in new[] { "Arm", "Hand", "Leg", "Foot" })
        {
            if (Donor(id + "Left") != Donor(id + "Right"))
                _unlinked.Add(id);
        }

        if (_slots.Count > 0 && !_slots.Contains(_slot))
            _slot = _slots[0];
        if (TabContainer.CurrentTab == TabParts)
            ShowParts();
    }

    private ProtoId<SpeciesPrototype> Donor(ProtoId<OrganCategoryPrototype> slot) =>
        Profile!.CustomSpecies!.Parts.GetValueOrDefault(slot, Profile.Species);

    private static string? PairName(string id) => id.EndsWith("Left", StringComparison.Ordinal)
        ? id[..^4] : id.EndsWith("Right", StringComparison.Ordinal) ? id[..^5] : null;

    private void SetPart(ProtoId<SpeciesPrototype> donor)
    {
        if (Profile?.CustomSpecies == null || _slots.Count == 0)
            return;

        Profile = Profile.Clone();
        var parts = Profile.CustomSpecies!.Parts;
        var pair = PairName(_slot.Id);
        foreach (var slot in _slots)
        {
            if (slot != _slot && (pair == null || _unlinked.Contains(pair) || PairName(slot.Id) != pair))
                continue;

            if (donor == Profile.Species)
                parts.Remove(slot);
            else
                parts[slot] = donor;
        }

        ShowParts();
        ReloadProfilePreview();
    }

    private void CyclePart(ProtoId<OrganCategoryPrototype> slot, int direction)
    {
        _accessory = null;
        _slot = slot;
        var index = _species.FindIndex(s => s.ID == Donor(slot));
        var visuals = _entManager.System<SharedVisualBodySystem>();
        for (var i = 0; i < _species.Count; i++)
        {
            index = (index + direction + _species.Count) % _species.Count;
            var donor = _species[index];
            if (!visuals.TryGetPartSprite(donor.ID, slot, Profile!.Sex, out var sprite, out _) ||
                sprite.RsiPath == null || sprite.State == null)
                continue;

            SetPart(donor.ID);
            return;
        }
    }

    private void ShowParts()
    {
        if (_slot.Id.EndsWith("Right", StringComparison.Ordinal) && PairName(_slot.Id) is { } pairId && !_unlinked.Contains(pairId))
            _slot = pairId + "Left";

        PartRows.RemoveAllChildren();
        PartItems.RemoveAllChildren();
        if (Profile?.CustomSpecies == null || _slots.Count == 0)
            return;

        foreach (var slot in _slots)
        {
            var pair = PairName(slot.Id);
            var linked = pair != null && !_unlinked.Contains(pair);
            if (linked && slot.Id == pair + "Right")
                continue;

            var title = linked ? Loc.GetString($"custom-species-pair-{pair!.ToLowerInvariant()}") : Loc.GetString($"markings-organ-{slot.Id}");
            var row = new BoxContainer { SeparationOverride = 3, MinHeight = 34 };
            var active = _accessory == null && slot == _slot;
            if (active)
                PartTitle.Text = title;

            var choose = new Button { Text = title, ToggleMode = true, Pressed = active, HorizontalExpand = true,
                ClipText = true, ToolTip = title };
            choose.OnPressed += _ =>
            {
                if (_accessory != null)
                    PartSearch.SetText("", invokeEvent: false);
                _accessory = null;
                _slot = slot;
                ShowParts();
            };
            row.AddChild(choose);
            if (pair != null && slot.Id == pair + "Left")
            {
                var link = new TextureButton { ToggleMode = true, Pressed = linked, StyleIdentifier = "RandomizerLockButton",
                    Scale = new(0.35f), VerticalAlignment = Control.VAlignment.Center,
                    ToolTip = Loc.GetString("custom-species-symmetry") };
                link.OnToggled += args =>
                {
                    _accessory = null;
                    if (args.Pressed)
                    {
                        _unlinked.Remove(pair);
                        if (PairName(_slot.Id) != pair)
                            _slot = slot;
                        var source = Donor(_slot);
                        _slot = slot;
                        SetPart(source);
                    }
                    else
                    {
                        _unlinked.Add(pair);
                        _slot = slot;
                        ShowParts();
                    }
                };
                row.AddChild(link);
            }
            else
                row.AddChild(new Control { MinWidth = 24 });

            var prev = new Button { Text = "◀" };
            var next = new Button { Text = "▶" };
            prev.OnPressed += _ => CyclePart(slot, -1);
            next.OnPressed += _ => CyclePart(slot, 1);
            row.AddChild(prev);
            var name = Loc.GetString(_prototypeManager.Index(Donor(slot)).Name);
            row.AddChild(new Label { Text = name, ToolTip = name, SetWidth = 94, ClipText = true, Align = Label.AlignMode.Center });
            row.AddChild(next);
            PartRows.AddChild(row);
        }

        if (Filters.ChildCount == 0)
            LoadCatalog();
        foreach (var category in Accessories)
            AddAccessoryRow(category);

        PartSearch.PlaceHolder = Loc.GetString(_accessory == null ? "custom-species-part-search" : "custom-species-mark-search");
        if (_accessory != null)
            return;

        var visuals = _entManager.System<SharedVisualBodySystem>();
        foreach (var source in _species)
        {
            var name = Loc.GetString(source.Name);
            var query = PartSearch.Text.Trim();
            if ((!name.Contains(query, StringComparison.CurrentCultureIgnoreCase) &&
                !source.ID.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                !visuals.TryGetPartSprite(source.ID, _slot, Profile.Sex, out var sprite, out _) ||
                sprite.RsiPath == null || sprite.State == null)
                continue;

            var icon = new SpriteSpecifier.Rsi(new ResPath(sprite.RsiPath), sprite.State);
            var tile = MakeTile(name, new[] { icon }, Donor(_slot) == source.ID, 132);
            tile.OnPressed += _ => SetPart(source.ID);
            PartItems.AddChild(tile);
        }
    }

    private void ClearAccessory(string category)
    {
        // Include overlays hidden by search. Wings and tails occupy the same layer but are independent.
        foreach (var item in _catalog.Where(e => Category(e.Item) == category && Selected(e)).ToArray())
            _markingsModel.TryDeselectMarking(item.Slot, item.Layer, item.Item.ID);
    }

    private void SetAccessory(string category, CatalogEntry? entry)
    {
        _accessory = category;
        if (entry == null)
            ClearAccessory(category);
        else if (!Selected(entry))
        {
            // The body list selects one base accessory. The marking catalog still supports extra layers.
            var old = _catalog.FirstOrDefault(e => Category(e.Item) == category && Selected(e) &&
                e.Layer != HumanoidVisualLayers.TailOverlay);
            if (old != null)
                _markingsModel.TryDeselectMarking(old.Slot, old.Layer, old.Item.ID);
            if (!_markingsModel.TrySelectMarking(entry.Slot, entry.Layer, entry.Item.ID) && old != null)
                _markingsModel.TrySelectMarking(old.Slot, old.Layer, old.Item.ID);
        }
        ShowParts();
    }

    private void AddAccessoryRow(string category)
    {
        var items = _catalog.Where(e => Category(e.Item) == category && e.Layer != HumanoidVisualLayers.TailOverlay).ToList();
        if (items.Count == 0)
            return;

        var title = Loc.GetString("custom-species-" + category);
        var none = Loc.GetString("custom-species-none");
        var current = items.FirstOrDefault(Selected);
        var active = _accessory == category;
        var row = new BoxContainer { SeparationOverride = 3, MinHeight = 34 };
        var choose = new Button { Text = title, ToggleMode = true, Pressed = active, HorizontalExpand = true };
        choose.OnPressed += _ =>
        {
            _accessory = category;
            PartSearch.SetText("", invokeEvent: false);
            ShowParts();
        };
        var prev = new Button { Text = "◀" };
        var next = new Button { Text = "▶" };
        void Cycle(int step)
        {
            var index = current == null ? 0 : items.IndexOf(current) + 1;
            var target = (index + step + items.Count + 1) % (items.Count + 1);
            SetAccessory(category, target == 0 ? null : items[target - 1]);
        }
        prev.OnPressed += _ => Cycle(-1);
        next.OnPressed += _ => Cycle(1);
        row.AddChild(choose);
        row.AddChild(new Control { MinWidth = 24 });
        row.AddChild(prev);
        row.AddChild(new TileCaption(current == null ? none : ShortName(current)) { SetWidth = 94, ToolTip = current?.Name });
        row.AddChild(next);
        PartRows.AddChild(row);
        if (!active)
            return;

        PartTitle.Text = title;
        var clear = NoneTile(current == null);
        clear.OnPressed += _ => SetAccessory(category, null);
        PartItems.AddChild(clear);
        var query = PartSearch.Text.Trim();
        foreach (var item in items)
        {
            if (!item.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) &&
                !item.Item.ID.Contains(query, StringComparison.OrdinalIgnoreCase))
                continue;
            var tile = MarkTile(item, TileHeight);
            tile.OnPressed += _ => SetAccessory(category, item);
            PartItems.AddChild(tile);
        }
    }

    private static Button NoneTile(bool selected) => new()
    {
        Text = Loc.GetString("custom-species-none"), ToggleMode = true, Pressed = selected,
        HorizontalExpand = true, SetHeight = TileHeight - 4, Margin = new Thickness(2),
    };

    private ContainerButton MakeTile(string name, IEnumerable<SpriteSpecifier> sprites, bool selected, int height,
        RsiDirection direction = RsiDirection.South)
    {
        var tile = new ContainerButton
        {
            StyleClasses = { ContainerButton.StyleClassButton },
            ToggleMode = true, Pressed = selected, ToolTip = name,
            HorizontalExpand = true, SetHeight = height - 4, Margin = new Thickness(2), RectClipContent = true,
        };
        var stack = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical,
            MouseFilter = Control.MouseFilterMode.Ignore, SeparationOverride = 0 };
        var preview = new TilePreview { VerticalExpand = true, MouseFilter = Control.MouseFilterMode.Ignore,
            RectClipContent = true, Margin = new Thickness(0, 4, 0, 2) };
        foreach (var sprite in sprites)
        {
            var state = _sprite.RsiStateLike(sprite);
            var view = state.RsiDirections == RsiDirectionType.Dir1 ? RsiDirection.South : direction;
            var texture = state.GetFrame(view, 0);
            if (!_previewBounds.TryGetValue(texture, out var bounds))
            {
                bounds = TilePreview.MeasureSprite(state, view, texture);
                _previewBounds.Add(texture, bounds);
            }
            preview.AddLayer(texture, bounds);
        }
        stack.AddChild(preview);
        stack.AddChild(new TileCaption(selected ? "✓ " + name : name));
        tile.AddChild(stack);
        return tile;
    }
}

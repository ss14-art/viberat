using Content.Client._Rat.Lobby.UI;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Localization;

namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    private void ShowMarkingColors()
    {
        MarkColors.RemoveAllChildren();
        ColorScroll.Visible = EditMark.Pressed && _activeMark != null;
        if (!ColorScroll.Visible || _activeMark is not { } entry ||
            _markingsModel.GetMarking(entry.Slot, entry.Layer, entry.Item.ID) is not { } marking)
            return;

        for (var i = 0; i < entry.Item.Sprites.Count; i++)
        {
            var layer = entry.Item.Sprites[i];
            if (layer.ForcedColoring)
                continue;

            var channel = i;
            var palette = new SpeciesPalette();
            palette.SetColor(marking.MarkingColors[i]);
            palette.Changed += color =>
            {
                _markingsModel.TrySetMarkingColor(entry.Slot, entry.Layer, entry.Item.ID, channel, color);
                if (_markingsModel.GetMarking(entry.Slot, entry.Layer, entry.Item.ID) is { } updated)
                    palette.SyncColor(updated.MarkingColors[channel]);
            };
            var label = IoCManager.Resolve<ILocalizationManager>().TryGetString(layer.GetLocId(entry.Item.ID), out var name)
                ? name : $"{entry.Name} {i + 1}";
            MarkColors.AddChild(new Label { Text = label });
            MarkColors.AddChild(palette);
            palette.Expand(MarkColors.ChildCount == 2);
        }
    }
}

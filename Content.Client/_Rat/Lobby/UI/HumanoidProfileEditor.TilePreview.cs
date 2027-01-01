using System.Numerics;
using Content.Client.Clickable;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Graphics.RSI;

namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    private readonly Dictionary<Texture, UIBox2> _previewBounds = new();

    // Preserve the start of long captions. The tooltip retains the full localized name.
    private sealed class TileCaption : Label
    {
        private readonly string _name;

        public TileCaption(string name)
        {
            _name = name;
            Text = name;
            Align = AlignMode.Center;
            MouseFilter = MouseFilterMode.Ignore;
        }

        protected override Vector2 MeasureOverride(Vector2 availableSize) =>
            new(0, base.MeasureOverride(availableSize).Y);

        protected override void Resized()
        {
            base.Resized();
            Text = _name;
            if (base.MeasureOverride(Size).X <= Width)
                return;

            var low = 0;
            var high = _name.Length;
            while (low + 1 < high)
            {
                var mid = (low + high) / 2;
                Text = _name[..mid] + "…";
                if (base.MeasureOverride(Size).X <= Width)
                    low = mid;
                else
                    high = mid;
            }
            Text = _name[..low] + "…";
        }
    }

    // RSI layers occupy a full body canvas. Fit the union of their visible regions so that
    // hands, eyes and other small parts remain legible without shifting individual layers.
    private sealed class TilePreview : Control
    {
        private readonly List<Texture> _layers = new();
        private Vector2 _min = new(float.MaxValue);
        private Vector2 _max;

        /// <summary>
        /// Computes the non-transparent bounding box of a sprite frame in texture pixel coordinates.
        /// Falls back to the full texture dimensions when a click map is unavailable.
        /// </summary>
        public static UIBox2 MeasureSprite(IRsiStateLike icon, RsiDirection direction, Texture texture)
        {
            var size = texture.Size;
            var fallback = new UIBox2(0, 0, size.X, size.Y);
            if (icon is not RSI.State state || size.X > 96 || size.Y > 96)
                return fallback;

            // Reuse the click mask, including its built-in padding, without reading GPU pixels.
            var masks = IoCManager.Resolve<IClickMapManager>();
            var left = size.X;
            var top = size.Y;
            var right = 0;
            var bottom = 0;
            for (var y = 0; y < size.Y; y += 2)
            for (var x = 0; x < size.X; x += 2)
            {
                if (!masks.IsOccluding(state.RSI, state.StateId, direction, 0, new(x, y)))
                    continue;

                left = Math.Min(x, left);
                top = Math.Min(y, top);
                right = Math.Max(x + 2, right);
                bottom = Math.Max(y + 2, bottom);
            }

            return right > left ? new UIBox2(left, top, right, bottom) : fallback;
        }

        /// <summary>
        /// Adds a sprite layer and expands the combined visible bounds using <paramref name="bounds"/> in texture pixel coordinates.
        /// </summary>
        public void AddLayer(Texture texture, UIBox2 bounds)
        {
            _layers.Add(texture);
            _min = Vector2.Min(_min, bounds.TopLeft);
            _max = Vector2.Max(_max, bounds.BottomRight);
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            if (_layers.Count == 0 || PixelWidth <= 0 || PixelHeight <= 0)
                return;

            var size = _max - _min;
            var zoom = Math.Min(10, Math.Min(PixelWidth / size.X, PixelHeight / size.Y));
            if (zoom >= 1)
                zoom = MathF.Floor(zoom);
            var position = ((Vector2) PixelSize - (_min + _max) * zoom) / 2;
            foreach (var layer in _layers)
                handle.DrawTextureRect(layer, UIBox2.FromDimensions(position, (Vector2) layer.Size * zoom));
        }
    }
}

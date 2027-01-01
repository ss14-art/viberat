using System.Numerics;

namespace Content.Shared.Body;

public sealed partial class VisualBodyComponent
{
    // Local bookkeeping for the profile owner. ScaleVisuals replicates the resulting scale.
    public Vector2? ScaleBeforeCustomization;
}

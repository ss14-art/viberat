using Content.Client.Eye.Blinking;
using Content.Shared.Eye.Blinking;

namespace Content.Client.Body;

public sealed partial class VisualBodySystem
{
    [Dependency] private ClientEyeBlinkingSystem _eyeBlinking = default!;

    protected override void OnCustomEyelidsChanged(Entity<EyeBlinkingComponent> ent)
    {
        _eyeBlinking.RefreshCustomEyelids(ent);
    }
}

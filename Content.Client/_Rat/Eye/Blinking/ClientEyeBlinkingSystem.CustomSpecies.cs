using Content.Shared.Eye.Blinking;

namespace Content.Client.Eye.Blinking;

public sealed partial class ClientEyeBlinkingSystem
{
    /// <summary>
    /// Rebuilds eyelid layers for a local preview entity when donor eyes change without a network state update.
    /// </summary>
    public void RefreshCustomEyelids(Entity<EyeBlinkingComponent> ent)
    {
        if (ent.Comp.LastEyelidsSprite == ent.Comp.EyelidsSprite)
            return;

        ent.Comp.LastEyelidsSprite = ent.Comp.EyelidsSprite;
        ent.Comp.LastEyelidsColor = ent.Comp.EyelidsColor;
        InitEyeBlinking(ent, GetActiveEntity(ent));
    }
}

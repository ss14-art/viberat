using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Content.Shared.Sprite;
using Content.Shared.Eye.Blinking;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Manager;

namespace Content.Shared.Body;

public abstract partial class SharedVisualBodySystem
{
    private static readonly ProtoId<OrganCategoryPrototype> EyesCategory = "Eyes";

    [Dependency] private ISerializationManager _spriteSerialization = default!;

    [Dependency] private SharedScaleVisualsSystem _scaleVisuals = default!;

    // Scale the fully dressed sprite once. Never modify fixtures or multiply the last preview scale.
    private void ApplyProportions(Entity<VisualBodyComponent?> body, CustomSpeciesProfile? profile)
    {
        if (!Resolve(body, ref body.Comp))
            return;

        var width = Math.Clamp(profile?.Width ?? 100, CustomSpeciesProfile.MinSize, CustomSpeciesProfile.MaxSize);
        var height = Math.Clamp(profile?.Height ?? 100, CustomSpeciesProfile.MinSize, CustomSpeciesProfile.MaxSize);
        if (width == 100 && height == 100)
        {
            if (body.Comp.ScaleBeforeCustomization is { } original)
            {
                _scaleVisuals.SetSpriteScale(body.Owner, original);
                body.Comp.ScaleBeforeCustomization = null;
            }
            return;
        }

        body.Comp.ScaleBeforeCustomization ??= _scaleVisuals.GetSpriteScale(body.Owner);
        var scale = body.Comp.ScaleBeforeCustomization.Value * new Vector2(width / 100f, height / 100f);
        if (_scaleVisuals.GetSpriteScale(body.Owner) != scale)
            _scaleVisuals.SetSpriteScale(body.Owner, scale);
    }

    private void CopyProportions(EntityUid source, EntityUid target)
    {
        if (!TryComp<VisualBodyComponent>(source, out var sourceBody) ||
            !TryComp<VisualBodyComponent>(target, out var targetBody) ||
            sourceBody.ScaleBeforeCustomization is not { } original ||
            original.X == 0f || original.Y == 0f)
            return;

        var factor = _scaleVisuals.GetSpriteScale(source) / original;
        targetBody.ScaleBeforeCustomization ??= _scaleVisuals.GetSpriteScale(target);
        var scale = targetBody.ScaleBeforeCustomization.Value * factor;
        if (_scaleVisuals.GetSpriteScale(target) != scale)
            _scaleVisuals.SetSpriteScale(target, scale);
    }

    /// <summary>
    /// Refreshes client-only eyelid layers when a local entity's donor eyes change.
    /// </summary>
    protected virtual void OnCustomEyelidsChanged(Entity<EyeBlinkingComponent> ent)
    {
    }

    private void ApplyCustomSprite(Entity<VisualOrganComponent> ent, Content.Shared.Preferences.HumanoidCharacterProfile character,
        ProtoId<OrganCategoryPrototype> slot, Sex sex)
    {
        if (!ent.Comp.HasCustomSprite && character.CustomSpecies?.Parts.ContainsKey(slot) != true)
            return;

        var donor = character.CustomSpecies?.Parts.GetValueOrDefault(slot, character.Species) ?? character.Species;
        if (!TryGetPartSprite(donor, slot, sex, out var sprite, out var layer) || !layer.Equals(ent.Comp.Layer))
            return;

        ent.Comp.HasCustomSprite = donor != character.Species;
        SetOrganAppearance(ent, sprite, ent.Comp.Displacement);

        // Only borrow eyelid graphics. Blink timing and status effects belong to the recipient.
        if (slot == EyesCategory && TryComp<EyeBlinkingComponent>(ent, out var eyes) &&
            _marking.GetOrgans(donor).TryGetValue(slot, out var source))
        {
            eyes.EyelidsSprite = ProtoMan.Index(source).TryComp<EyeBlinkingComponent>(out var donorEyes, Factory)
                ? donorEyes.EyelidsSprite
                : null;
            Dirty(ent, eyes);
            OnCustomEyelidsChanged((ent, eyes));
        }
    }

    /// <summary>
    /// Resolves a copy of the visual sprite data and target layer for an external organ category of a playable donor species.
    /// Sets <paramref name="sprite"/> and <paramref name="layer"/> to null when the species or slot is unavailable.
    /// </summary>
    public bool TryGetPartSprite(ProtoId<SpeciesPrototype> species, ProtoId<OrganCategoryPrototype> slot,
        Sex sex, [NotNullWhen(true)] out PrototypeLayerData? sprite, [NotNullWhen(true)] out Enum? layer)
    {
        sprite = null;
        layer = null;
        if (!CustomSpeciesProfile.IsExternal(slot) ||
            !ProtoMan.TryIndex(species, out var source) || !source.RoundStart ||
            !_marking.GetOrgans(species).TryGetValue(slot, out var organ) ||
            !ProtoMan.TryIndex(organ, out var proto) ||
            !proto.TryComp<VisualOrganComponent>(out var visual, Factory))
            return false;

        // Sprite color and sex-specific state are mutable on each organ.
        sprite = _spriteSerialization.CreateCopy(visual.Data, notNullableOverride: true);
        if (visual.SexStateOverrides?.TryGetValue(sex, out var state) == true)
            sprite.State = state;

        layer = visual.Layer;
        return true;
    }
}

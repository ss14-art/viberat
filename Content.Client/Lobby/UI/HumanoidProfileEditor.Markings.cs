namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    private void UpdateMarkings()
    {
        if (Profile == null)
        {
            return;
        }

        // rat-edit start
        // Keep base organ layers. Only the lobby uses the mixed marking group and its limits.
        var organs = _markingManager.GetMarkingData(Profile.Species);
        if (Profile.CustomSpecies != null)
        {
            foreach (var (slot, data) in organs)
                organs[slot] = data with { Group = Content.Shared.Humanoid.Markings.MarkingManager.CustomGroup };
        }
        _markingsModel.OrganData = organs;
        // rat-edit end
        _markingsModel.OrganProfileData = _markingManager.GetProfileData(Profile.Species, Profile.Sex, Profile.Appearance.SkinColor, Profile.Appearance.EyeColor);
        _markingsModel.Markings = Profile.Appearance.Markings;
    }

    private void OnMarkingChange()
    {
        if (Profile is null)
            return;

        Profile = Profile.WithCharacterAppearance(Profile.Appearance.WithMarkings(_markingsModel.Markings));
        ReloadProfilePreview();
        SetDirty();
    }
}

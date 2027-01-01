using Content.Server.Database;
using Content.Shared.Humanoid;
using Robust.Shared.Utility;

namespace Content.Server.Preferences.Managers;

public sealed partial class ServerPreferencesManager
{
    private CustomSpeciesProfile? ReadCustomSpecies(Profile profile)
    {
        if (profile.CustomSpecies == null)
            return null;

        try
        {
            return _serialization.Read<CustomSpeciesProfile>(profile.CustomSpecies.RootElement.ToDataNode(), notNullableOverride: true);
        }
        catch (Exception e)
        {
            Logger.WarningS("preferences", $"Invalid custom species in slot {profile.Slot} ({e.GetType().Name})");
            return null;
        }
    }
}

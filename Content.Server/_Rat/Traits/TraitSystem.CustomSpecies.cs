using System.Linq;
using Content.Shared.GameTicking;
using Content.Shared.Traits;
using Robust.Shared.Prototypes;

namespace Content.Server.Traits;

public sealed partial class TraitSystem
{
    private IEnumerable<ProtoId<TraitPrototype>> GetSpawnTraits(PlayerSpawnCompleteEvent args)
    {
        IEnumerable<ProtoId<TraitPrototype>> traits = args.Profile.TraitPreferences;
        if (args.Profile.CustomSpecies != null)
        {
            var mob = args.Mob;
            traits = args.Profile.GetValidTraits(traits.Where(id =>
                ProtoMan.TryIndex(id, out var trait) &&
                !_whitelistSystem.IsWhitelistFail(trait.Whitelist, mob) &&
                !_whitelistSystem.IsWhitelistPass(trait.Blacklist, mob)), ProtoMan);
        }

        return traits;
    }
}

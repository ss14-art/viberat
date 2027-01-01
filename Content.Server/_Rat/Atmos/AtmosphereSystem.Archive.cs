using Content.Shared.Atmos;

namespace Content.Server.Atmos.EntitySystems;

public sealed partial class AtmosphereSystem
{
    // Per-tile archive reuse adapted from CMU 33356a419361 (AGPL-3.0).
    // AirArchived is the current per-tile simulation snapshot: gameplay reads the slot,
    // never retains old references. TileAtmosphere constructors clone mutable air;
    // an immutable initial archive can instead alias live air. Detach when ownership
    // is not suitable for reuse, or malformed input needs the original constructor behavior.
    private static bool TryReuseArchive(TileAtmosphere tile, GasMixture air)
    {
        if (tile.AirArchived is not { Immutable: false } archive ||
            ReferenceEquals(archive, air) ||
            air.Moles is not { Length: Atmospherics.AdjustedNumberOfGases } ||
            archive.Moles is not { Length: Atmospherics.AdjustedNumberOfGases } ||
            ReferenceEquals(archive.Moles, air.Moles) ||
            float.IsNaN(air.Temperature))
        {
            return false;
        }

        archive.CopyFrom(air);
        // The original constructor always produces fresh, zeroed reaction results.
        Array.Clear(archive.ReactionResults);
        return true;
    }
}

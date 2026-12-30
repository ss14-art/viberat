using Robust.Shared.Utility;

namespace Content.Client.Changelog;

public sealed partial class ChangelogManager
{
    private static readonly ResPath ChangelogDirectory = new("/Changelog");
    private static readonly ResPath LegacyRatlogPath = ChangelogDirectory / "Ratlog.yml";
    private static readonly ResPath OwnerRatlogPath = ChangelogDirectory / "_Rat" / "Ratlog.yml";

    /// <summary>
    /// Keeps the original top-level changelog contract and admits only the relocated Ratlog.
    /// If both paths exist, the owner-local file is authoritative; never load the same log twice.
    /// </summary>
    internal static bool ShouldLoadChangelog(ResPath file, bool hasOwnerRatlog)
    {
        if (file.Extension != "yml")
            return false;

        return file == OwnerRatlogPath ||
            file.Directory == ChangelogDirectory && (!hasOwnerRatlog || file != LegacyRatlogPath);
    }
}

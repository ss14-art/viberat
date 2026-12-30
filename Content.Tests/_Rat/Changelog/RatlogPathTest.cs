using Content.Client.Changelog;
using NUnit.Framework;
using Robust.Shared.Utility;

namespace Content.Tests._Rat.Changelog;

[TestFixture]
public sealed class RatlogPathTest
{
    /// <summary>
    /// Preserves the existing root log selection and prevents loading duplicate or nested logs.
    /// </summary>
    [TestCase("/Changelog/Changelog.yml", false, true)]
    [TestCase("/Changelog/Changelog.yml", true, true)]
    [TestCase("/Changelog/Admin.yml", true, true)]
    [TestCase("/Changelog/Maps.yml", true, true)]
    [TestCase("/Changelog/Rules.yml", true, true)]
    [TestCase("/Changelog/Ratlog.yml", false, true)]
    [TestCase("/Changelog/Ratlog.yml", true, false)]
    [TestCase("/Changelog/_Rat/Ratlog.yml", true, true)]
    [TestCase("/Changelog/_Rat/Other.yml", true, false)]
    [TestCase("/Changelog/_Rat/nested/Ratlog.yml", true, false)]
    [TestCase("/Changelog/Parts/Ratlog.yml", true, false)]
    [TestCase("/Changelog/Ratlog.yaml", false, false)]
    [TestCase("/Changelog/_rat/Ratlog.yml", true, false)]
    public void ChangelogPathsRetainLegacySelection(string path, bool hasOwnerRatlog, bool expected)
    {
        Assert.That(ChangelogManager.ShouldLoadChangelog(new ResPath(path), hasOwnerRatlog), Is.EqualTo(expected));
    }
}

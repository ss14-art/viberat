using System.Collections.Generic;
using System.Linq;
using Content.Client.Changelog;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._Rat.Changelog;

[TestFixture]
public sealed class RatlogLoadingTest : GameTest
{
    [SidedDependency(Side.Client)] private readonly ChangelogManager _changelog = default!;
    [SidedDependency(Side.Client)] private readonly IResourceManager _resources = default!;

    /// <summary>
    /// Ensures the shipped Ratlog is loaded once from its owner path with the original identity and ordering.
    /// </summary>
    [Test]
    public async Task OwnerRatlogRemainsVisibleAlongsideBaseChangelogs()
    {
        Task<List<ChangelogManager.Changelog>> loading = null!;
        await Client.WaitAssertion(() =>
        {
            Assert.That(_resources.ContentFileExists(new ResPath("/Changelog/_Rat/Ratlog.yml")), Is.True);
            Assert.That(_resources.ContentFileExists(new ResPath("/Changelog/Ratlog.yml")), Is.False);
            loading = _changelog.LoadChangelog();
        });

        var logs = await loading;
        var ratlogs = logs.Where(log => log.Name == "Ratlog").ToArray();
        Assert.That(ratlogs, Has.Length.EqualTo(1));
        var ratlog = ratlogs[0];
        Assert.That(ratlog.AdminOnly, Is.False);
        Assert.That(ratlog.Order, Is.EqualTo(4));
        Assert.That(ratlog.Entries, Is.Not.Empty);
        Assert.That(ratlog.Entries.Select(entry => entry.Id).Distinct().Count(), Is.EqualTo(ratlog.Entries.Count));
        Assert.That(logs.Count(log => log.Name == ChangelogManager.MainChangelogName), Is.EqualTo(1));
        Assert.That(logs.Select(log => log.Order), Is.Ordered);
    }
}

using System.Numerics;
using System.Linq;
using Content.Server.Station.Systems;
using Content.Server._Rat.Station;
using NUnit.Framework;
using Robust.Shared.Random;
using Robust.Shared.Maths;
using Robust.Shared.Physics;

namespace Content.Tests._Rat.Station;

[TestFixture]
public sealed class StationSpawnScatterTest
{
    /// <summary>
    /// An exact placement does not consume any random values. Seeded positive-radius placements
    /// stay within the disc, span its quadrants and distribute by area rather than by radius.
    /// </summary>
    [Test]
    public void SamplesAreaAndPreservesRandomStreamAtZeroRadius()
    {
        var random = new RobustRandom();
        var reference = new RobustRandom();
        random.SetSeed(123456);
        reference.SetSeed(123456);
        var center = new Vector2(-128.25f, 64.5f);
        Assert.That(ServerStationSystem.SampleStationPosition(center, 0, random), Is.EqualTo(center));
        Assert.That(random.Next(), Is.EqualTo(reference.Next()));

        const int count = 2048;
        const float radius = 30;
        var insideHalfRadius = 0;
        var quadrants = new int[4];
        for (var i = 0; i < count; i++)
        {
            var delta = ServerStationSystem.SampleStationPosition(center, radius, random) - center;
            Assert.That(delta.LengthSquared(), Is.LessThanOrEqualTo(radius * radius));
            if (delta.LengthSquared() < radius * radius / 4)
                insideHalfRadius++;

            quadrants[(delta.X < 0 ? 1 : 0) | (delta.Y < 0 ? 2 : 0)]++;
        }

        // Half the radius covers one quarter of the area, not half.
        Assert.That(insideHalfRadius, Is.InRange(count / 5, count * 3 / 10));
        foreach (var quadrant in quadrants)
            Assert.That(quadrant, Is.InRange(count / 5, count * 3 / 10));
    }
    [TestCase(5f, true)]
    [TestCase(1f, false)]
    [TestCase(2.001f, false)]
    [TestCase(0f, false)]
    public void OccupiedSampleFindsSafePositionWithDiscPreference(float radius, bool expectedInside)
    {
        var box = new Box2(-1, -1, 1, 1);
        var obstacles = new[] { box };
        // Independent double/float-safe geometric oracle for the required solver clearance.
        bool Clear(Vector2 candidate) =>
            System.Math.Abs((double) candidate.X) > 2.0 + PhysicsConstants.LinearSlop ||
            System.Math.Abs((double) candidate.Y) > 2.0 + PhysicsConstants.LinearSlop;

        Assert.That(StationPlacementSearch.TryFind(Vector2.Zero, Vector2.Zero, radius,
            [box], obstacles, Clear, out var position), Is.True);
        Assert.That(Clear(position), Is.True);
        Assert.That(position.Length() <= radius, Is.EqualTo(expectedInside));
        // A nearest rectangle edge with a small physics clearance, not an arbitrary distant jump.
        Assert.That(position.Length(), Is.InRange(2f, 2.03f));
        Assert.That(StationPlacementSearch.TryFind(Vector2.Zero, Vector2.Zero, radius,
            [box], obstacles, Clear, out var repeat), Is.True);
        Assert.That(repeat, Is.EqualTo(position));
    }
    [Test]
    public void CrowdedSearchBudgetStillProducesSafeFallback()
    {
        var box = new Box2(-1, -1, 1, 1);
        var obstacles = Enumerable.Repeat(box, 257).ToArray();
        bool Clear(Vector2 candidate) =>
            System.Math.Abs((double) candidate.X) > 2.0 + PhysicsConstants.LinearSlop ||
            System.Math.Abs((double) candidate.Y) > 2.0 + PhysicsConstants.LinearSlop;

        Assert.That(StationPlacementSearch.TryFind(Vector2.Zero, Vector2.Zero, 5,
            [box], obstacles, Clear, out var position), Is.True);
        Assert.That(Clear(position), Is.True);
    }
}

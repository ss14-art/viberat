using System.Numerics;
using Content.Server.Station.Systems;
using NUnit.Framework;
using Robust.Shared.Random;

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
}

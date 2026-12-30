using System.Numerics;
using Robust.Shared.Physics;

namespace Content.Server._Rat.Station;

/// <summary>
/// Deterministic translation search for a set of grid AABBs. Existing overlaps within one moving
/// group are intentional and are not considered. Only a caller-verified candidate is accepted.
/// </summary>
internal static class StationPlacementSearch
{
    // Allow room for float arithmetic on the forbidden rectangle boundaries. The actual engine
    // AABBs are recomputed by the caller before accepting a candidate, including the clear path.
    private const double Margin = 2 * PhysicsConstants.LinearSlop;
    private const int MaxRectangles = 256;

    private readonly record struct Rectangle(double Left, double Bottom, double Right, double Top);

    /// <summary>
    /// Find a nearest boundary candidate to the original sample, first inside its scatter disc.
    /// No extra RNG is consumed. If the disc is blocked, try nearby outside positions, then four
    /// conservative escape positions outside the complete occupied envelope.
    /// </summary>
    internal static bool TryFind(
        Vector2 desired,
        Vector2 center,
        float radius,
        IReadOnlyList<Box2> moving,
        IReadOnlyCollection<Box2> occupied,
        Func<Vector2, bool> canPlace,
        out Vector2 position)
    {
        // The caller already tested desired with exact actual bounds.
        if (radius > 0 && SearchBoundaries(desired, center, radius, moving, occupied, canPlace, out position))
            return true;

        if (SearchBoundaries(desired, center, null, moving, occupied, canPlace, out position))
            return true;

        // If a crowded layout exceeds the candidate budget, the extrema still bound every
        // obstacle. Escape in a cardinal direction, then verify actual transformed grid bounds.
        var left = double.PositiveInfinity;
        var bottom = double.PositiveInfinity;
        var right = double.NegativeInfinity;
        var top = double.NegativeInfinity;
        foreach (var obstacle in occupied)
        {
            left = Math.Min(left, obstacle.Left);
            bottom = Math.Min(bottom, obstacle.Bottom);
            right = Math.Max(right, obstacle.Right);
            top = Math.Max(top, obstacle.Top);
        }

        var relativeLeft = double.PositiveInfinity;
        var relativeBottom = double.PositiveInfinity;
        var relativeRight = double.NegativeInfinity;
        var relativeTop = double.NegativeInfinity;
        foreach (var box in moving)
        {
            relativeLeft = Math.Min(relativeLeft, (double) box.Left - desired.X);
            relativeBottom = Math.Min(relativeBottom, (double) box.Bottom - desired.Y);
            relativeRight = Math.Max(relativeRight, (double) box.Right - desired.X);
            relativeTop = Math.Max(relativeTop, (double) box.Top - desired.Y);
        }

        // Repeated increments move outward past float boundary rounding, not across the map.
        // Try both sides of each axis; an unrepresentable result simply cannot be used.
        Span<Vector2> escapes =
        [
            new(Outward(left - relativeRight - Margin, false), desired.Y),
            new(Outward(right - relativeLeft + Margin, true), desired.Y),
            new(desired.X, Outward(bottom - relativeTop - Margin, false)),
            new(desired.X, Outward(top - relativeBottom + Margin, true)),
        ];

        position = default;
        var best = double.PositiveInfinity;
        foreach (var escape in escapes)
        {
            var distance = DistanceSquared(escape, desired);
            if (!float.IsFinite(escape.X) || !float.IsFinite(escape.Y) || distance >= best || !canPlace(escape))
                continue;

            best = distance;
            position = escape;
        }

        return double.IsFinite(best);
    }

    private static bool SearchBoundaries(
        Vector2 desired,
        Vector2 center,
        float? radius,
        IReadOnlyList<Box2> moving,
        IReadOnlyCollection<Box2> occupied,
        Func<Vector2, bool> canPlace,
        out Vector2 position)
    {
        // For each pair, translating the group anchor into this rectangle would make the
        // member AABB intersect the obstacle. Their union bounds the forbidden positions.
        var rectangles = new List<Rectangle>();
        foreach (var member in moving)
        {
            foreach (var obstacle in occupied)
            {
                var rect = new Rectangle(
                    obstacle.Left - ((double) member.Right - desired.X) - Margin,
                    obstacle.Bottom - ((double) member.Top - desired.Y) - Margin,
                    obstacle.Right - ((double) member.Left - desired.X) + Margin,
                    obstacle.Top - ((double) member.Bottom - desired.Y) + Margin);

                if (radius is { } r &&
                    (rect.Left > center.X + (double) r || rect.Right < center.X - (double) r ||
                     rect.Bottom > center.Y + (double) r || rect.Top < center.Y - (double) r))
                    continue;

                if (rectangles.Count == MaxRectangles)
                {
                    // In a pathological/crowded area, stop the bounded preference search
                    // and let the caller try the deterministic outside fallback.
                    position = default;
                    return false;
                }

                rectangles.Add(rect);
            }
        }

        var best = double.PositiveInfinity;
        var result = default(Vector2);
        var radiusSquared = radius is { } rad ? (double) rad * rad : double.PositiveInfinity;

        void Consider(double x, double y)
        {
            // Conversion can round a chord endpoint just outside the original disc. Round the
            // two coordinates inward in that case, then always validate the actual float position.
            var candidate = new Vector2((float) x, (float) y);
            if (!float.IsFinite(candidate.X) || !float.IsFinite(candidate.Y))
                return;

            if (DistanceSquared(candidate, center) > radiusSquared)
            {
                candidate.X = RoundToward(candidate.X, center.X);
                candidate.Y = RoundToward(candidate.Y, center.Y);
                if (DistanceSquared(candidate, center) > radiusSquared)
                    return;
            }

            var distance = DistanceSquared(candidate, desired);
            if (distance > best || distance == best &&
                (candidate.X > result.X || candidate.X == result.X && candidate.Y >= result.Y))
                return;

            // Cheap rejection using the padded analytical rectangles, then exact actual bounds.
            foreach (var rect in rectangles)
            {
                if (candidate.X > rect.Left + Margin && candidate.X < rect.Right - Margin &&
                    candidate.Y > rect.Bottom + Margin && candidate.Y < rect.Top - Margin)
                    return;
            }

            if (!canPlace(candidate))
                return;

            best = distance;
            result = candidate;
        }

        void Edge(double coordinate, double low, double high, bool vertical)
        {
            // Inside a disc, each rectangle edge is clipped by a chord.
            if (radius != null)
            {
                var delta = coordinate - (vertical ? center.X : center.Y);
                var remaining = radiusSquared - delta * delta;
                if (remaining < 0)
                    return;

                var extent = Math.Sqrt(remaining);
                var middle = vertical ? center.Y : center.X;
                low = Math.Max(low, middle - extent);
                high = Math.Min(high, middle + extent);
                if (low > high)
                    return;
            }

            void Point(double value)
            {
                if (value < low || value > high)
                    return;

                if (vertical)
                    Consider(coordinate, value);
                else
                    Consider(value, coordinate);
            }

            // Nearest projection on the segment, its endpoints (including chord intersections),
            // and every crossing edge of another rectangle. These cover the boundary of the
            // rectilinear forbidden union, without an unbounded spiral or coarse angular sampling.
            Point(Math.Clamp(vertical ? desired.Y : desired.X, low, high));
            Point(low);
            Point(high);
            foreach (var other in rectangles)
            {
                if (vertical ? coordinate < other.Left || coordinate > other.Right
                             : coordinate < other.Bottom || coordinate > other.Top)
                    continue;

                Point(vertical ? other.Bottom : other.Left);
                Point(vertical ? other.Top : other.Right);
            }
        }

        foreach (var rect in rectangles)
        {
            Edge(rect.Left, rect.Bottom, rect.Top, true);
            Edge(rect.Right, rect.Bottom, rect.Top, true);
            Edge(rect.Bottom, rect.Left, rect.Right, false);
            Edge(rect.Top, rect.Left, rect.Right, false);
        }

        position = result;
        return double.IsFinite(best);
    }

    private static float RoundToward(float value, float center)
    {
        if (value > center)
            return MathF.BitDecrement(value);

        return value < center ? MathF.BitIncrement(value) : value;
    }

    internal static float Outward(double value, bool positive)
    {
        var rounded = (float) value;
        if (!float.IsFinite(rounded))
            return rounded;

        return positive ? MathF.BitIncrement(rounded) : MathF.BitDecrement(rounded);
    }

    private static double DistanceSquared(Vector2 a, Vector2 b)
    {
        var dx = (double) a.X - b.X;
        var dy = (double) a.Y - b.Y;
        return dx * dx + dy * dy;
    }
}

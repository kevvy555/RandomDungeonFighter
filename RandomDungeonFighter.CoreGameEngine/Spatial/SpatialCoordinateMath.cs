namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Arithmetic on the existing segment/local coordinate contract without flattening absolute addresses.</summary>
public static class SpatialCoordinateMath
{
    public static SpatialCoordinate Normalize(SpatialCoordinate position, int segmentSize)
        => Translate(position, segmentSize, 0, 0, 0);

    public static SpatialCoordinate Translate(SpatialCoordinate position, int segmentSize,
        double dx, double dy, double dz)
    {
        Validate(position, segmentSize);
        var x = ShiftAxis(position.Segment.SegX, position.Local.X + dx, segmentSize);
        var y = ShiftAxis(position.Segment.SegY, position.Local.Y + dy, segmentSize);
        var z = ShiftAxis(position.Segment.SegZ, position.Local.Z + dz, segmentSize);
        var result = new SpatialCoordinate(x.Segment, y.Segment, z.Segment, x.Local, y.Local, z.Local);
        if (!result.IsValid)
            throw new OverflowException("Position reached the reserved invalid segment address.");
        return result;
    }

    public static (double X, double Y, double Z) RelativeTo(SpatialCoordinate position,
        SpatialCoordinate origin, int segmentSize)
    {
        Validate(position, segmentSize);
        Validate(origin, segmentSize);
        return (
            AxisDifference(position.Segment.SegX, origin.Segment.SegX, position.Local.X, origin.Local.X, segmentSize),
            AxisDifference(position.Segment.SegY, origin.Segment.SegY, position.Local.Y, origin.Local.Y, segmentSize),
            AxisDifference(position.Segment.SegZ, origin.Segment.SegZ, position.Local.Z, origin.Local.Z, segmentSize));
    }

    /// <summary>Converts legacy continuous segment units at the migration boundary only.</summary>
    public static SpatialCoordinate FromSegmentUnits(double x, double y, double z, int size)
    {
        if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
        static (long Segment, float Local) Convert(double value, int size)
        {
            if (!double.IsFinite(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            var floor = Math.Floor(value);
            return (checked((long)floor), (float)((value - floor) * size));
        }
        var sx = Convert(x, size);
        var sy = Convert(y, size);
        var sz = Convert(z, size);
        return Normalize(new SpatialCoordinate(sx.Segment, sy.Segment, sz.Segment,
            sx.Local, sy.Local, sz.Local), size);
    }

    private static double AxisDifference(long segment, long origin, float local, float originLocal, int size)
        => (double)((Int128)segment - origin) * size + (double)local - originLocal;

    private static (long Segment, float Local) ShiftAxis(long segment, double local, int size)
    {
        if (!double.IsFinite(local))
            throw new ArgumentOutOfRangeException(nameof(local), "Position must be finite.");

        var shift = checked((long)Math.Floor(local / size));
        var remainder = local % size;
        if (remainder < 0)
            remainder += size;

        var localFloat = (float)remainder;
        var resultSegment = checked(segment + shift);
        // A value just below the boundary can round up when stored in the float local coordinate.
        if (localFloat >= size)
        {
            resultSegment = checked(resultSegment + 1);
            localFloat = 0;
        }
        return (resultSegment, localFloat);
    }

    private static void Validate(SpatialCoordinate position, int size)
    {
        if (size <= 0)
            throw new ArgumentOutOfRangeException(nameof(size));
        if (!position.IsValid || !float.IsFinite(position.Local.X) ||
            !float.IsFinite(position.Local.Y) || !float.IsFinite(position.Local.Z))
            throw new ArgumentException("An existing finite world position is required.", nameof(position));
    }
}

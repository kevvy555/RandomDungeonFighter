namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>A voxel in the universal grid; integer local coordinates never flatten remote segments.</summary>
public readonly record struct VoxelAddress(SegmentAddress Segment, int X, int Y, int Z)
{
    public static VoxelAddress FromPosition(SpatialCoordinate position, int size)
    {
        var normalized = SpatialCoordinateMath.Normalize(position, size);
        return new(normalized.Segment, (int)Math.Floor(normalized.Local.X),
            (int)Math.Floor(normalized.Local.Y), (int)Math.Floor(normalized.Local.Z));
    }

    /// <summary>Converts an existing absolute tile storage key without floating-point conversion.</summary>
    public static VoxelAddress FromAbsolute(long x, long y, long z, int size)
    {
        if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
        var sx = Shift(0, x, size); var sy = Shift(0, y, size); var sz = Shift(0, z, size);
        return new(new SegmentAddress(sx.Segment, sy.Segment, sz.Segment), sx.Local, sy.Local, sz.Local);
    }

    public (long X, long Y, long Z) ToAbsolute(int size)
    {
        if (size <= 0 || (uint)X >= (uint)size || (uint)Y >= (uint)size || (uint)Z >= (uint)size)
            throw new ArgumentOutOfRangeException(nameof(size));
        return (checked((long)((Int128)Segment.SegX * size + X)),
            checked((long)((Int128)Segment.SegY * size + Y)),
            checked((long)((Int128)Segment.SegZ * size + Z)));
    }

    public VoxelAddress Offset(int x, int y, int z, int size)
    {
        if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
        var sx = Shift(Segment.SegX, (long)X + x, size);
        var sy = Shift(Segment.SegY, (long)Y + y, size);
        var sz = Shift(Segment.SegZ, (long)Z + z, size);
        return new(new SegmentAddress(sx.Segment, sy.Segment, sz.Segment), sx.Local, sy.Local, sz.Local);
    }

    public SpatialCoordinate Center => new(Segment, new LocalPosition(X + 0.5f, Y + 0.5f, Z + 0.5f));

    private static (long Segment, int Local) Shift(long segment, long local, int size)
    {
        var quotient = local / size;
        var remainder = local % size;
        if (remainder < 0) { remainder += size; quotient--; }
        return (checked(segment + quotient), (int)remainder);
    }
}

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Identifies a segment in the universal sparse 3D grid.
/// Uses <see langword="long"/> coordinates for an effectively unlimited address space.
/// </summary>
public readonly record struct SegmentAddress(long SegX, long SegY, long SegZ)
{
    /// <summary>The origin segment at (0, 0, 0).</summary>
    public static readonly SegmentAddress Origin = new(0, 0, 0);

    /// <summary>
    /// Sentinel value meaning "no segment". Used by <see cref="SpatialCoordinate.None"/>
    /// to indicate an object is not placed in the world (e.g. held in inventory).
    /// </summary>
    public static readonly SegmentAddress Invalid = new(long.MinValue, long.MinValue, long.MinValue);

    /// <summary>
    /// Returns the neighbour address offset by the given delta on each axis.
    /// </summary>
    public SegmentAddress Offset(long dx, long dy, long dz) => new(SegX + dx, SegY + dy, SegZ + dz);

    public override string ToString() => $"({SegX}, {SegY}, {SegZ})";
}

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// A universally unambiguous position: segment address plus local offset within that segment.
/// This is the ONLY coordinate system in the universe (v4 req 7.2).
/// </summary>
public readonly record struct SpatialCoordinate(SegmentAddress Segment, LocalPosition Local)
{
    public SpatialCoordinate(long segX, long segY, long segZ, float x, float y, float z)
        : this(new SegmentAddress(segX, segY, segZ), new LocalPosition(x, y, z)) { }

    public override string ToString() => $"Seg{Segment} Local{Local}";
}

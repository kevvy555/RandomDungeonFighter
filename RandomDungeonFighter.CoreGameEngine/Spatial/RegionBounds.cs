namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Axis-aligned bounding box in segment coordinates.
/// Used as a spatial utility and as the default bounding box for regions.
/// Regions may use an <see cref="IRegionShape"/> for finer-grained overlap and tile masking.
/// </summary>
public readonly record struct RegionBounds(SegmentAddress Min, SegmentAddress Max)
{
    /// <summary>
    /// Returns <see langword="true"/> if the given segment address is inside (inclusive) this bounding box.
    /// </summary>
    public bool Contains(SegmentAddress address) =>
        address.SegX >= Min.SegX && address.SegX <= Max.SegX &&
        address.SegY >= Min.SegY && address.SegY <= Max.SegY &&
        address.SegZ >= Min.SegZ && address.SegZ <= Max.SegZ;

    public override string ToString() => $"[{Min} .. {Max}]";
}

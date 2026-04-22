namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// An axis-aligned bounding box region shape.
/// Segments are either fully inside or fully outside — no partial coverage.
/// This is the default shape when no explicit shape is provided to a <see cref="Region"/>.
/// </summary>
public sealed class AabbRegionShape : IRegionShape
{
    public RegionBounds BoundingBox { get; }

    public AabbRegionShape(RegionBounds bounds)
    {
        BoundingBox = bounds;
    }

    /// <inheritdoc/>
    public bool Overlaps(SegmentAddress address) => BoundingBox.Contains(address);

    /// <inheritdoc/>
    /// <remarks>
    /// Always returns <see langword="null"/> because an AABB aligns perfectly
    /// with segment boundaries — every tile in an overlapping segment is inside.
    /// </remarks>
    public bool[,]? ComputeTileMask(SegmentAddress address, int segmentSizeTiles) => null;
}

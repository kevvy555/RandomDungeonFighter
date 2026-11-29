namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// A spherical region shape defined by a centre point and radius in segment-coordinate space.
/// Supports partial segment coverage: edge segments where the sphere surface cuts through
/// will have a tile mask indicating which tiles are inside and which are outside.
/// </summary>
/// <remarks>
/// Coordinate system: each segment at address (SX, SY, SZ) occupies the unit cube
/// [SX, SX+1) × [SY, SY+1) × [SZ, SZ+1). The centre of the origin segment is (0.5, 0.5, 0.5).
/// A sphere with centre (0.5, 0.5, 0.5) and radius 3.0 covers a ball of 3 segment-units
/// in every direction from the centre of the origin segment.
/// </remarks>
public sealed class SphereRegionShape : IRegionShape
{
    /// <summary>Centre X in segment-coordinate space.</summary>
    public double CenterX { get; }

    /// <summary>Centre Y in segment-coordinate space.</summary>
    public double CenterY { get; }

    /// <summary>Centre Z in segment-coordinate space.</summary>
    public double CenterZ { get; }

    /// <summary>Radius in segment-coordinate units.</summary>
    public double Radius { get; }

    public RegionBounds BoundingBox { get; }

    public SphereRegionShape(double centerX, double centerY, double centerZ, double radius)
    {
        if (radius <= 0)
            throw new ArgumentOutOfRangeException(nameof(radius), "Radius must be positive.");

        CenterX = centerX;
        CenterY = centerY;
        CenterZ = centerZ;
        Radius = radius;

        var minSeg = new SegmentAddress(
            (long)Math.Floor(centerX - radius),
            (long)Math.Floor(centerY - radius),
            (long)Math.Floor(centerZ - radius));
        var maxSeg = new SegmentAddress(
            (long)Math.Floor(centerX + radius),
            (long)Math.Floor(centerY + radius),
            (long)Math.Floor(centerZ + radius));

        BoundingBox = new RegionBounds(minSeg, maxSeg);
    }

    /// <inheritdoc/>
    public bool Overlaps(SegmentAddress address)
    {
        // Quick AABB rejection
        if (!BoundingBox.Contains(address))
            return false;

        // Sphere–cube intersection: find closest point on the unit cube to the sphere centre
        var closestX = Math.Clamp(CenterX, (double)address.SegX, address.SegX + 1.0);
        var closestY = Math.Clamp(CenterY, (double)address.SegY, address.SegY + 1.0);
        var closestZ = Math.Clamp(CenterZ, (double)address.SegZ, address.SegZ + 1.0);

        var dx = closestX - CenterX;
        var dy = closestY - CenterY;
        var dz = closestZ - CenterZ;

        return (dx * dx + dy * dy + dz * dz) <= (Radius * Radius);
    }

    /// <inheritdoc/>
    public bool[,]? ComputeTileMask(SegmentAddress address, int segmentSizeTiles)
    {
        // Optimisation: if all 8 corners of the segment cube are inside the sphere,
        // the entire segment is inside (sphere is convex) — return null.
        if (AllCornersInside(address))
            return null;

        var radiusSq = Radius * Radius;
        var tileSize = 1.0 / segmentSizeTiles;
        var mask = new bool[segmentSizeTiles, segmentSizeTiles];

        for (var y = 0; y < segmentSizeTiles; y++)
        for (var x = 0; x < segmentSizeTiles; x++)
        {
            // Tile centre in segment-coordinate space
            var tileWorldX = address.SegX + (x + 0.5) * tileSize;
            var tileWorldY = address.SegY + (y + 0.5) * tileSize;
            var tileWorldZ = address.SegZ + 0.5; // Centre of segment Z range

            var dx = tileWorldX - CenterX;
            var dy = tileWorldY - CenterY;
            var dz = tileWorldZ - CenterZ;

            mask[y, x] = (dx * dx + dy * dy + dz * dz) <= radiusSq;
        }

        return mask;
    }

    /// <summary>Tests an individual voxel centre on all three axes, without allocating a mask.</summary>
    public bool ContainsVoxel(SegmentAddress address, int segmentSizeTiles, int x, int y, int z)
    {
        if (segmentSizeTiles <= 0)
            throw new ArgumentOutOfRangeException(nameof(segmentSizeTiles));
        if ((uint)x >= (uint)segmentSizeTiles || (uint)y >= (uint)segmentSizeTiles ||
            (uint)z >= (uint)segmentSizeTiles)
            throw new ArgumentOutOfRangeException(nameof(x), "Voxel must be inside the segment.");
        if (!BoundingBox.Contains(address))
            return false;

        var dx = address.SegX - CenterX + (x + 0.5) / segmentSizeTiles;
        var dy = address.SegY - CenterY + (y + 0.5) / segmentSizeTiles;
        var dz = address.SegZ - CenterZ + (z + 0.5) / segmentSizeTiles;
        return dx * dx + dy * dy + dz * dz <= Radius * Radius;
    }

    private bool AllCornersInside(SegmentAddress address)
    {
        var radiusSq = Radius * Radius;

        for (var cx = 0; cx <= 1; cx++)
        for (var cy = 0; cy <= 1; cy++)
        for (var cz = 0; cz <= 1; cz++)
        {
            var dx = (address.SegX + cx) - CenterX;
            var dy = (address.SegY + cy) - CenterY;
            var dz = (address.SegZ + cz) - CenterZ;

            if ((dx * dx + dy * dy + dz * dz) > radiusSq)
                return false;
        }

        return true;
    }
}

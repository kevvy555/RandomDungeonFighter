using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Regions;

/// <summary>
/// Defines the spatial shape of a region within the universal segment grid.
/// Supports both coarse segment-level containment checks and fine tile-level
/// boundary masks for partial segment coverage (v4 req 4.4).
/// </summary>
public interface IRegionShape
{
    /// <summary>
    /// The axis-aligned bounding box enclosing this shape.
    /// Used for quick rejection in spatial queries.
    /// </summary>
    RegionBounds BoundingBox { get; }

    /// <summary>
    /// Coarse check: does the segment at the given address overlap this shape?
    /// A segment occupies a unit cube [SegX, SegX+1) × [SegY, SegY+1) × [SegZ, SegZ+1)
    /// in segment-coordinate space.
    /// </summary>
    bool Overlaps(SegmentAddress address);

    /// <summary>
    /// Fine check: which tiles within the segment are inside this shape?
    /// Returns <see langword="null"/> if the entire segment is fully inside
    /// (optimisation — all tiles covered, no mask needed).
    /// Returns a <c>bool[y, x]</c> mask where <see langword="true"/> means
    /// the tile is inside the shape.
    /// Only called for segments where <see cref="Overlaps"/> returned <see langword="true"/>.
    /// </summary>
    /// <param name="address">The segment address.</param>
    /// <param name="segmentSizeTiles">Number of tiles per segment axis.</param>
    bool[,]? ComputeTileMask(SegmentAddress address, int segmentSizeTiles);
}

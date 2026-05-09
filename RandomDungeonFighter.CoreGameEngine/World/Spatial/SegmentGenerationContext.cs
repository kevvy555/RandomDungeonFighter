using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Spatial;

/// <summary>
/// Carries all the information a content provider needs when generating
/// a segment, including the owning region and optional tile mask.
/// </summary>
public sealed class SegmentGenerationContext
{
    /// <summary>The segment being generated.</summary>
    public required Segment Segment { get; init; }

    /// <summary>
    /// Optional border constraints from neighbouring segments for edge stitching (v4 req 18.2).
    /// Null when no neighbours have been generated yet.
    /// </summary>
    public BorderConstraints? Borders { get; init; }

    /// <summary>
    /// The specific region this provider is generating content for.
    /// </summary>
    public required Region Region { get; init; }

    /// <summary>
    /// The full region stack for this segment, ordered outermost to innermost.
    /// Useful for providers that need to inspect the hierarchy.
    /// </summary>
    public required IReadOnlyList<Region> RegionStack { get; init; }

    /// <summary>
    /// Tile mask from the region's shape. Null means all tiles are inside the region.
    /// When non-null, <c>TileMask[y, x] == true</c> means the tile belongs to this region.
    /// Providers should only generate content for masked-in tiles.
    /// </summary>
    public bool[,]? TileMask { get; init; }

    /// <summary>
    /// Composite tile buffer built by the painter's algorithm before content generation.
    /// Contains the base material (<see cref="SegmentTileKind"/>) at each tile position
    /// after all regions have painted outermost-to-innermost.
    /// Providers can inspect this to know the full composite picture of the segment.
    /// </summary>
    public required SegmentTileBuffer Buffer { get; init; }
}

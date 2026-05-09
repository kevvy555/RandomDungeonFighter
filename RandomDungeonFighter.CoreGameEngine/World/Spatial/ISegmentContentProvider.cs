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
/// Generates content for a segment. Selected based on the most specific
/// region containing the segment (v4 req 6.5).
/// </summary>
public interface ISegmentContentProvider
{
    /// <summary>
    /// The base tile kind this provider paints during compositional generation.
    /// The painter's algorithm fills the <see cref="SegmentTileBuffer"/> with this
    /// value for every tile inside the owning region's shape.
    /// Defaults to <see cref="SegmentTileKind.Space"/> (passive — no overwrite).
    /// </summary>
    SegmentTileKind BaseTileKind => SegmentTileKind.Space;

    /// <summary>
    /// Generates content for the given segment using the provided generation context.
    /// </summary>
    /// <param name="context">
    /// Contains the segment, border constraints, owning region, region stack,
    /// and an optional tile mask describing which tiles belong to this region.
    /// </param>
    /// <returns>The generated content to assign to the segment.</returns>
    ISegmentContent Generate(SegmentGenerationContext context);
}

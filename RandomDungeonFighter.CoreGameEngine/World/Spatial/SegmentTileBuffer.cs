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
/// Mutable tile grid used during compositional segment generation.
/// The outermost-to-innermost painter's algorithm paints base materials
/// into this buffer before the innermost provider generates full content.
/// </summary>
public sealed class SegmentTileBuffer
{
    /// <summary>Tile grid size (tiles per axis).</summary>
    public int Size { get; }

    /// <summary>
    /// Base material at each tile position.
    /// Indexed as <c>Tiles[y, x]</c>. Initialised to <see cref="SegmentTileKind.Space"/>.
    /// </summary>
    public SegmentTileKind[,] Tiles { get; }

    public SegmentTileBuffer(int size)
    {
        Size = size;
        Tiles = new SegmentTileKind[size, size];
        // Default value of the enum (Space = 0) fills the array.
    }

    /// <summary>
    /// Paints the given tile kind onto all tiles that pass the mask.
    /// A null mask means all tiles are inside (paint everything).
    /// </summary>
    public void Paint(SegmentTileKind kind, bool[,]? mask)
    {
        for (var y = 0; y < Size; y++)
        for (var x = 0; x < Size; x++)
        {
            if (mask is null || mask[y, x])
                Tiles[y, x] = kind;
        }
    }
}

using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.ContentProviders;

/// <summary>
/// Generates solid-rock content for segments that belong to a CelestialBody
/// but have no more specific sub-region (v4 req — non-dungeon = solid rock).
/// </summary>
public sealed class RockContentProvider : ISegmentContentProvider
{
    private readonly int _segmentSizeTiles;
    private readonly bool _walkable;

    /// <param name="walkable">
    /// When true, rock tiles are generated as walkable floor (density &lt; 0) instead of
    /// solid walls. Used for celestial body surface exploration where the player walks on rock.
    /// </param>
    public RockContentProvider(int segmentSizeTiles, bool walkable = false)
    {
        _segmentSizeTiles = segmentSizeTiles;
        _walkable = walkable;
    }

    public SegmentTileKind BaseTileKind => SegmentTileKind.Rock;

    public ISegmentContent Generate(SegmentGenerationContext context)
    {
        var size = _segmentSizeTiles;
        var seed = context.Segment.DerivedSeed;
        var buffer = context.Buffer;

        var map = new DensityMap(size, size);
        var tileMap = new TileMap(size, size);

        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            if (buffer.Tiles[y, x] == SegmentTileKind.Rock)
            {
                if (_walkable)
                {
                    map.At(x, y) = -1f;
                    tileMap.Tiles[y][x] = TileType.Floor;
                }
                else
                {
                    map.At(x, y) = 1f;
                    tileMap.Tiles[y][x] = TileType.Wall;
                }
            }
            else
            {
                // Outside the region shape (space/void) — solid wall blocks movement
                map.At(x, y) = 1f;
                tileMap.Tiles[y][x] = TileType.Wall;
            }
        }

        var player = new PlaceholderEntity(EntityId.New(), 0f, 0f);
        var world = new SegmentWorld(map, player);

        return SegmentContent.CreateSimple(map, tileMap, world, seed);
    }
}

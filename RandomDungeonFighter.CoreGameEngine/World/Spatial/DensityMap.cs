using RandomDungeonFighter.CoreGameEngine.Items.Common;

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
/// Semantic tile classification written alongside the signed density field.
/// The density field encodes ±1f (solid/walkable) for ContourRenderer and collision.
/// This enum carries the actual tile meaning for rendering.
/// </summary>
public enum VoxelTileType : byte
{
    Rock = 0,           // solid, un-dug rock
    Floor = 1,          // dug out / generic walkable
    Shaft = 2,          // vertical shaft (up/down access)
    Stairs = 3,         // staircase tile
    Room = 4,           // room floor
    Corridor = 5,       // corridor floor
    Door = 6,           // door tile
    OutsideSphere = 7,  // beyond the sphere boundary (void)
    JunctionCross = 8,
    JunctionT = 9,
    JunctionRight = 10,
    JunctionLeft = 11,
    JunctionDeadEnd = 12,
    JunctionEntrance = 13,
    JunctionStairs = 14,
    JunctionRoomStairs = 15,
}

public sealed class DensityMap
{
    public int Width { get; }
    public int Height { get; }

    // Signed density field (row-major):
    //  density < 0 => empty/walkable
    //  density > 0 => solid/wall
    //  density == 0 => boundary
    // Values are always ±1; used only for ContourRenderer and distance-field collision.
    public float[] Density { get; }

    // Tile type map (row-major): semantic classification used by the renderer.
    // Parallel to Density[].
    public byte[] TileTypes { get; }

    // Per-tile direction (row-major): CardinalDirection ordinal (0=N,1=E,2=S,3=W), 255=none.
    public byte[] TileDirections { get; }

    // Per-tile marker (row-major): 0=none, 1=center (arrow), 2=input, 3=output.
    public byte[] TileMarkers { get; }

    // Per-tile structure ID (row-major): -1=none, >=0 = generation structure id.
    public int[] TileStructureIds { get; }

    // Per-tile material ID (row-major): default(DefinitionId) = use body default material.
    public DefinitionId[] TileMaterialIds { get; }

    public DensityMap(int width, int height)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

        Width = width;
        Height = height;
        Density = new float[width * height];
        TileTypes = new byte[width * height];
        TileDirections = new byte[width * height];
        TileMarkers = new byte[width * height];
        TileStructureIds = new int[width * height];
        TileMaterialIds = new DefinitionId[width * height];
        Array.Fill(TileDirections, (byte)255);
        Array.Fill(TileStructureIds, -1);
    }

    public ref float At(int x, int y) => ref Density[(y * Width) + x];

    public ref byte AtType(int x, int y) => ref TileTypes[(y * Width) + x];

    public ref byte AtDirection(int x, int y) => ref TileDirections[(y * Width) + x];

    public ref byte AtMarker(int x, int y) => ref TileMarkers[(y * Width) + x];

    public ref int AtStructureId(int x, int y) => ref TileStructureIds[(y * Width) + x];

    public ref DefinitionId AtMaterialId(int x, int y) => ref TileMaterialIds[(y * Width) + x];

    public float Sample(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height)
            return 1f;

        return Density[(y * Width) + x];
    }

    public VoxelTileType SampleType(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height)
            return VoxelTileType.Rock;

        return (VoxelTileType)TileTypes[(y * Width) + x];
    }

    public byte SampleDirection(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height)
            return 255;

        return TileDirections[(y * Width) + x];
    }

    public byte SampleMarker(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height)
            return 0;

        return TileMarkers[(y * Width) + x];
    }

    public int SampleStructureId(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height)
            return -1;

        return TileStructureIds[(y * Width) + x];
    }

    public DefinitionId SampleMaterialId(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height)
            return default;

        return TileMaterialIds[(y * Width) + x];
    }
}

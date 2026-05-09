using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Spatial;

public enum TileType
{
    Wall = 0,
    Floor = 1,
    Door = 2
}

public sealed class TileMap
{
    public int Width { get; }
    public int Height { get; }

    public TileType[][] Tiles { get; }

    public HashSet<(int X, int Y)> Doors { get; } = [];

    public TileMap(int width, int height)
    {
        Width = width;
        Height = height;

        Tiles = new TileType[height][];
        for (var y = 0; y < height; y++)
            Tiles[y] = new TileType[width];
    }

    public bool IsWall(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height)
            return true;

        var tile = Tiles[y][x];
        return tile == TileType.Wall || tile == TileType.Door;
    }
}

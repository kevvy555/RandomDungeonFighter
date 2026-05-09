using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Entities;

public sealed class TileLayer
{
    private readonly Dictionary<(int X, int Y, int LayerDepth), Tile> _tiles = new();

    public IReadOnlyDictionary<(int X, int Y, int LayerDepth), Tile> Tiles => _tiles;

    public bool TryGetTile(int x, int y, int layerDepth, out Tile tile)
        => _tiles.TryGetValue((x, y, layerDepth), out tile!);

    public void SetTile(Tile tile)
        => _tiles[(tile.GridX, tile.GridY, tile.LayerDepth)] = tile;

    public void ApplyTile(Tile tile, TileMap map, DensityMap densityMap)
    {
        if (!IsInBounds(tile.GridX, tile.GridY, map, densityMap))
            return;

        _tiles[(tile.GridX, tile.GridY, tile.LayerDepth)] = tile;
        map.Tiles[tile.GridY][tile.GridX] = tile.TileType;
        densityMap.At(tile.GridX, tile.GridY) = tile.TileType == TileType.Floor ? -1f : 1f;
    }

    public bool RemoveTile(int x, int y, int layerDepth, TileMap map, DensityMap densityMap)
    {
        if (!IsInBounds(x, y, map, densityMap))
            return false;

        var removed = _tiles.Remove((x, y, layerDepth));
        map.Tiles[y][x] = TileType.Floor;
        densityMap.At(x, y) = -1f;
        return removed;
    }

    public bool TryOpenDoor(int x, int y, int layerDepth, TileMap map, DensityMap densityMap)
    {
        if (!IsInBounds(x, y, map, densityMap))
            return false;

        if (!_tiles.TryGetValue((x, y, layerDepth), out var tile))
            return false;

        if (tile.ObjectType != "Door")
            return false;

        tile.IsOpen = true;
        tile.IsWalkable = true;
        tile.TileType = TileType.Floor;
        ApplyTile(tile, map, densityMap);
        return true;
    }

    public bool TryCloseDoor(int x, int y, int layerDepth, TileMap map, DensityMap densityMap)
    {
        if (!IsInBounds(x, y, map, densityMap))
            return false;

        if (!_tiles.TryGetValue((x, y, layerDepth), out var tile))
            return false;

        if (tile.ObjectType != "Door")
            return false;

        tile.IsOpen = false;
        tile.IsWalkable = false;
        tile.TileType = TileType.Door;
        ApplyTile(tile, map, densityMap);
        return true;
    }

    private static bool IsInBounds(int x, int y, TileMap map, DensityMap densityMap)
        => x >= 0 && y >= 0 && x < map.Width && y < map.Height && x < densityMap.Width && y < densityMap.Height;
}

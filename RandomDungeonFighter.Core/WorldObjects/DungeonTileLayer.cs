using System.Collections.Generic;
using RandomDungeonFighter.Application.DungeonGen;

namespace RandomDungeonFighter.Core.WorldObjects;

public sealed class DungeonTileLayer
{
    private readonly Dictionary<(int X, int Y), DungeonTile> _tiles = new();

    public IReadOnlyDictionary<(int X, int Y), DungeonTile> Tiles => _tiles;

    public bool TryGetTile(int x, int y, out DungeonTile tile)
        => _tiles.TryGetValue((x, y), out tile!);

    public void SetTile(DungeonTile tile)
        => _tiles[(tile.GridX, tile.GridY)] = tile;

    public void ApplyTile(DungeonTile tile, DungeonMap map, DungeonDensityMap densityMap)
    {
        if (!IsInBounds(tile.GridX, tile.GridY, map, densityMap))
            return;

        _tiles[(tile.GridX, tile.GridY)] = tile;
        map.Tiles[tile.GridY][tile.GridX] = tile.TileType;
        densityMap.At(tile.GridX, tile.GridY) = tile.TileType == TileType.Floor ? -1f : 1f;
    }

    public bool RemoveTile(int x, int y, DungeonMap map, DungeonDensityMap densityMap)
    {
        if (!IsInBounds(x, y, map, densityMap))
            return false;

        var removed = _tiles.Remove((x, y));
        map.Tiles[y][x] = TileType.Floor;
        densityMap.At(x, y) = -1f;
        return removed;
    }

    public bool TryOpenDoor(int x, int y, DungeonMap map, DungeonDensityMap densityMap)
    {
        if (!IsInBounds(x, y, map, densityMap))
            return false;

        if (!_tiles.TryGetValue((x, y), out var tile))
            return false;

        if (tile.ObjectType != "Door")
            return false;

        tile.IsOpen = true;
        tile.IsWalkable = true;
        tile.TileType = TileType.Floor;
        ApplyTile(tile, map, densityMap);
        return true;
    }

    public bool TryCloseDoor(int x, int y, DungeonMap map, DungeonDensityMap densityMap)
    {
        if (!IsInBounds(x, y, map, densityMap))
            return false;

        if (!_tiles.TryGetValue((x, y), out var tile))
            return false;

        if (tile.ObjectType != "Door")
            return false;

        tile.IsOpen = false;
        tile.IsWalkable = false;
        tile.TileType = TileType.Door;
        ApplyTile(tile, map, densityMap);
        return true;
    }

    private static bool IsInBounds(int x, int y, DungeonMap map, DungeonDensityMap densityMap)
        => x >= 0 && y >= 0 && x < map.Width && y < map.Height && x < densityMap.Width && y < densityMap.Height;
}

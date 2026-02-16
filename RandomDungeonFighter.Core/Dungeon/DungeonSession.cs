using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.Core.WorldObjects;

namespace RandomDungeonFighter.Core.Dungeon;

public sealed class DungeonSession
{
    public Guid CharacterId { get; }

    public DungeonSessionConfig Config { get; }

    public DungeonDensityMap Map { get; }

    public DungeonMap TileMap { get; }

    public DungeonTileLayer TileLayer { get; }

    public DungeonWorld World { get; }

    public DungeonSession(Guid characterId, DungeonSessionConfig config, DungeonDensityMap map, DungeonMap tileMap, DungeonTileLayer tileLayer, DungeonWorld world)
    {
        CharacterId = characterId;
        Config = config;
        Map = map;
        TileMap = tileMap;
        TileLayer = tileLayer;
        World = world;
    }

    public static DungeonSession Create(Guid characterId, DungeonSessionConfig config)
    {
        var gen = new DungeonDensityGenerator();
        var map = gen.Generate2(
            config.Width,
            config.Height,
            config.Seed,
            config.RoomCount,
            config.MinRoomSize / 2,  // Convert diameter to radius
            config.MaxRoomSize / 2,  // Convert diameter to radius
            config.EnableCircles,
            config.EnableSquares,
            config.EnableRectangles,
            config.EnablePolygons,
            config.MinPassageWidth,
            config.MaxPassageWidth);

        var tileMap = new DungeonMap(config.Width, config.Height);
        var tileLayer = new DungeonTileLayer();

        const float defaultWallDurability = 100f;
        const float defaultDoorDurability = 60f;

        for (var y = 0; y < config.Height; y++)
        for (var x = 0; x < config.Width; x++)
        {
            var isWall = map.Sample(x, y) > 0f;
            tileMap.Tiles[y][x] = isWall ? TileType.Wall : TileType.Floor;

            if (isWall)
            {
                var tile = new DungeonTile
                {
                    GridX = x,
                    GridY = y,
                    TileType = TileType.Wall,
                    IsWalkable = false,
                    IsDestructible = true,
                    Durability = defaultWallDurability,
                    MaxDurability = defaultWallDurability,
                    ObjectType = "Wall"
                };

                tileLayer.ApplyTile(tile, tileMap, map);
            }
        }

        PlaceDoors(tileMap, tileLayer, map, defaultDoorDurability);

        var start = DungeonSpawn.FindFirstFloor(map);
        var world = new DungeonWorld(map, start.X + 0.5f, start.Y + 0.5f);

        return new DungeonSession(characterId, config, map, tileMap, tileLayer, world);
    }

    private static void PlaceDoors(DungeonMap tileMap, DungeonTileLayer tileLayer, DungeonDensityMap densityMap, float doorDurability)
    {
        for (var y = 1; y < tileMap.Height - 1; y++)
        {
            for (var x = 1; x < tileMap.Width - 1; x++)
            {
                if (tileMap.Tiles[y][x] != TileType.Floor)
                    continue;

                var up = tileMap.Tiles[y - 1][x];
                var down = tileMap.Tiles[y + 1][x];
                var left = tileMap.Tiles[y][x - 1];
                var right = tileMap.Tiles[y][x + 1];

                var verticalDoor = up == TileType.Wall && down == TileType.Wall && left == TileType.Floor && right == TileType.Floor;
                var horizontalDoor = left == TileType.Wall && right == TileType.Wall && up == TileType.Floor && down == TileType.Floor;

                if ((verticalDoor || horizontalDoor) && (x + y) % 7 == 0)
                {
                    tileMap.Doors.Add((x, y));
                    var tile = new DungeonTile
                    {
                        GridX = x,
                        GridY = y,
                        TileType = TileType.Door,
                        IsWalkable = false,
                        IsOpen = false,
                        IsDestructible = true,
                        Durability = doorDurability,
                        MaxDurability = doorDurability,
                        ObjectType = "Door"
                    };
                    tileLayer.ApplyTile(tile, tileMap, densityMap);
                }
            }
        }
    }
}

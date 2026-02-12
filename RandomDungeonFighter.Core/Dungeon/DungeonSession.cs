using RandomDungeonFighter.Application.DungeonGen;

namespace RandomDungeonFighter.Core.Dungeon;

public sealed class DungeonSession
{
    public Guid CharacterId { get; }

    public DungeonSessionConfig Config { get; }

    public DungeonDensityMap Map { get; }

    public DungeonWorld World { get; }

    public DungeonSession(Guid characterId, DungeonSessionConfig config, DungeonDensityMap map, DungeonWorld world)
    {
        CharacterId = characterId;
        Config = config;
        Map = map;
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

        var start = DungeonSpawn.FindFirstFloor(map);
        var world = new DungeonWorld(map, start.X + 0.5f, start.Y + 0.5f);

        return new DungeonSession(characterId, config, map, world);
    }
}

namespace RandomDungeonFighter.CoreGameEngine.Dungeon;

public sealed record DungeonSessionConfig(
    int Width,
    int Height,
    int Seed,
    float PlayerSpeedTilesPerSecond,
    int RoomCount = 20,
    int MinRoomSize = 8,
    int MaxRoomSize = 24,
    bool EnableCircles = true,
    bool EnableSquares = true,
    bool EnableRectangles = true,
    bool EnablePolygons = true,
    int MinPassageWidth = 2,
    int MaxPassageWidth = 6,
    int MinLevelCount = 2,
    int MaxLevelCount = 10,
    int MinRockLayersPerLevel = 4,
    int MaxRockLayersPerLevel = 10
);

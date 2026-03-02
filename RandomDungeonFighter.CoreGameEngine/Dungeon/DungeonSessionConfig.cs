namespace RandomDungeonFighter.CoreGameEngine.Dungeon;

public sealed record DungeonSessionConfig(
    int SegmentSizeTiles,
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
    int MinDungeonWidth = 1,
    int MaxDungeonWidth = 3,
    int MinDungeonLength = 1,
    int MaxDungeonLength = 3,
    int MinDungeonHeight = 1,
    int MaxDungeonHeight = 3,
    int MaxDungeonSegments = 12,
    string GalaxyName = "Default Galaxy",
    string SolarSystemName = "Default System",
    string CelestialBodyName = "Dungeon Planet",
    string DungeonName = "The Dungeon"
);

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed record SessionConfig(
    int SegmentSizeTiles,
    int Seed,
    float PlayerSpeedTilesPerSecond,
    int RoomCount = 20,
    int MinRoomCount = 1,
    int MinRoomSize = 8,
    int MaxRoomSize = 24,
    int MinRoomSpacing = 10,
    int MaxRoomSpacing = 100,
    bool EnableCircles = true,
    bool EnableSquares = true,
    bool EnableRectangles = true,
    bool EnablePolygons = true,
    int MinPassageWidth = 2,
    int MaxPassageWidth = 6,

    // Level allocation — Z-slice range (absolute tile Z coordinates).
    // 0 = "use full sphere range" (sentinel, auto-calculated from sphere).
    int MinLevel = 0,
    int MaxLevel = 0,

    // Segment allocation — how many of the sphere's spatial segments are eligible.
    int MinSegments = 1,
    int MaxSegments = 0,
    bool AllSegments = true,
    bool RandomSegments = false,

    // Multiple isolated dungeons within the celestial body.
    int MinDungeonCount = 1,
    int MaxDungeonCount = 1,

    // Per-dungeon level count — how many Z-slice levels a single dungeon can have.
    int MinDungeonLevels = 2,
    int MaxDungeonLevels = 10,

    // Legacy parameters — used by the CreateWithSpatial / DungeonLayout.Generate path only.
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

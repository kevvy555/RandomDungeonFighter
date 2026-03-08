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

    // Corridor parameters
    int MinCorridorLength = 5,
    int MaxCorridorLength = 50,
    int MinCorridorWidth = 2,
    int MaxCorridorWidth = 6,

    // Junction chance percentages (must sum to 100)
    int JunctionRoomChancePercent = 50,
    int CrossJunctionPercent = 20,
    int TJunctionPercent = 20,
    int RightTurnPercent = 15,
    int LeftTurnPercent = 15,
    int CorridorToStairsPercent = 15,
    int DeadEndPercent = 15,
    int RoomStairsChancePercent = 10,

    // Door parameters
    int MinDoorsPerCorridor = 0,
    int MaxDoorsPerCorridor = 3,
    int MinDoorsPerRoom = 1,
    int MaxDoorsPerRoom = 4,
    int MinDoorWidth = 1,
    int MaxDoorWidth = 3,
    int MinimumDoorSpacing = 3,

    // Polygon room parameters
    int MinPolygonVertices = 5,
    int MaxPolygonVertices = 12,

    // Spacing and placement
    int MinimumStructureSpacing = 2,
    int MaxPlacementAttempts = 20,
    int DungeonSeed = 0,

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

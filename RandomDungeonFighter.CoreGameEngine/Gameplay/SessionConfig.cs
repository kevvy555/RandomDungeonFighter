namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed record SessionConfig(
    int SegmentSizeTiles,
    int Seed,
    float PlayerSpeedTilesPerSecond,
    int RoomCount = 44,
    int MinRoomCount = 48,
    int MinRoomSize = 7,
    int MaxRoomSize = 7,
    int MinRoomSpacing = 10,
    int MaxRoomSpacing = 50,
    bool EnableCircles = false,
    bool EnableSquares = true,
    bool EnableRectangles = false,
    bool EnablePolygons = false,
    int MinPassageWidth = 1,
    int MaxPassageWidth = 1,

    // Corridor parameters
    int MinCorridorLength = 10,
    int MaxCorridorLength = 20,
    int MinCorridorWidth = 1,
    int MaxCorridorWidth = 1,

    // Junction chance percentages (must sum to 100)
    int JunctionRoomChancePercent = 47,
    int CrossJunctionPercent = 9,
    int TJunctionPercent = 25,
    int RightTurnPercent = 34,
    int LeftTurnPercent = 24,
    int DeadEndPercent = 8,

    // Door parameters
    int MinDoorsPerCorridor = 1,
    int MaxDoorsPerCorridor = 1,
    int MinDoorsPerRoom = 1,
    int MaxDoorsPerRoom = 1,
    int MinDoorWidth = 1,
    int MaxDoorWidth = 1,
    int MinimumDoorSpacing = 2,
    int LockedDoorPercent = 15,
    int DoorSwingMode = 2, // 0=BothWays, 1=OneWay, 2=Random

    // Polygon room parameters
    int MinPolygonVertices = 5,
    int MaxPolygonVertices = 24,

    // Spacing and placement
    int MinimumStructureSpacing = 1,
    int MaxPlacementAttempts = 24,
    int DungeonSeed = 0,

    // Level spacing — Z-tile gap between dungeon levels is randomised in [MinLevelSpacing, MaxLevelSpacing].
    int MinLevelSpacing = 1,
    int MaxLevelSpacing = 1,

    // Level allocation — Z-slice range (absolute tile Z coordinates).
    // 0 = "use full sphere range" (sentinel, auto-calculated from sphere).
    int MinLevel = -64,
    int MaxLevel = 192,

    // Segment allocation — how many of the sphere's spatial segments are eligible.
    int MinSegments = 1,
    int MaxSegments = 27,
    bool AllSegments = true,
    bool RandomSegments = false,

    // Multiple isolated dungeons within the celestial body.
    int MinDungeonCount = 1,
    int MaxDungeonCount = 1,

    // Per-dungeon level count — how many Z-slice levels a single dungeon can have.
    int MinDungeonLevels = 1,
    int MaxDungeonLevels = 144,

    // Stair generation — percentage chance (0-100) that stairs to the next level
    // are placed after each corridor or room during normal generation.  Once one
    // staircase succeeds the roll is disabled for the rest of the level.
    // ForceStairPlacement still acts as a fallback if the roll never fires.
    int StairChancePercent = 50,

    // Monster spawning parameters
    int MonsterBaseBudget = 500,
    int MaxMonstersPerRoom = 20,
    int MaxMonstersPerCorridor = 5,
    int MonsterMaxPerLevel = 2000,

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
)
{
    /// <summary>New physical sessions carve face-connected stair passages. Older saves retain their original topology.</summary>
    public bool UseConnectedPhysicalStairs { get; init; }

    /// <summary>New campaign entry choice, shared by host and joining players.</summary>
    public bool StartInPhysicalDungeon { get; init; }

    // Two occupied one-voxel levels need an intervening solid voxel. The
    // continuous stair carver removes that barrier only along the stair route.
    public const int MinimumPhysicalLevelSpacing = 2;

    public SessionConfig WithPhysicalLevelSpacing() => !UseConnectedPhysicalStairs ? this : this with
    {
        MinLevelSpacing = Math.Max(MinimumPhysicalLevelSpacing, MinLevelSpacing),
        MaxLevelSpacing = Math.Max(MinimumPhysicalLevelSpacing, MaxLevelSpacing)
    };
    // Physical multiplayer must transmit the same bounds used by host generation.
    public int PhysicalMinPlanetRadius { get; init; } = 1;
    public int PhysicalMaxPlanetRadius { get; init; } = 5;
}

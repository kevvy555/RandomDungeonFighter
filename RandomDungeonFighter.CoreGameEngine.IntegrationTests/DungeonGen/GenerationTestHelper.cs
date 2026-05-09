using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Shared helper methods and default configurations for dungeon generation integration tests.
/// </summary>
internal static class GenerationTestHelper
{
    /// <summary>Default segment size in tiles used across all tests.</summary>
    public const int DefaultSegSize = 16;

    /// <summary>Default seed for deterministic tests.</summary>
    public const int DefaultSeed = 42;

    /// <summary>
    /// Creates a sphere centred at (0.5, 0.5, 0.5) with the given radius.
    /// </summary>
    public static SphereRegionShape CreateSphere(double radius = 5.0)
        => new(0.5, 0.5, 0.5, radius);

    /// <summary>
    /// Creates a default <see cref="SessionConfig"/> suitable for integration tests.
    /// Uses moderate values to ensure generation completes quickly while still exercising
    /// all code paths.
    /// </summary>
    public static SessionConfig DefaultConfig(
        int roomCount = 10,
        int minRoomCount = 1,
        int minDungeonLevels = 2,
        int maxDungeonLevels = 4,
        int dungeonSeed = 0)
        => new(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: roomCount,
            MinRoomCount: minRoomCount,
            MinRoomSize: 4,
            MaxRoomSize: 12,
            MinRoomSpacing: 4,
            MaxRoomSpacing: 20,
            EnableCircles: true,
            EnableSquares: true,
            EnableRectangles: true,
            EnablePolygons: true,
            MinCorridorLength: 3,
            MaxCorridorLength: 20,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 4,
            JunctionRoomChancePercent: 50,
            CrossJunctionPercent: 20,
            TJunctionPercent: 20,
            RightTurnPercent: 15,
            LeftTurnPercent: 15,
            DeadEndPercent: 15,
            MinDoorsPerCorridor: 0,
            MaxDoorsPerCorridor: 2,
            MinDoorsPerRoom: 1,
            MaxDoorsPerRoom: 3,
            MinDoorWidth: 1,
            MaxDoorWidth: 2,
            MinimumDoorSpacing: 2,
            MinPolygonVertices: 5,
            MaxPolygonVertices: 8,
            MinimumStructureSpacing: 1,
            MaxPlacementAttempts: 15,
            DungeonSeed: dungeonSeed,
            MinDungeonCount: 1,
            MaxDungeonCount: 1,
            MinDungeonLevels: minDungeonLevels,
            MaxDungeonLevels: maxDungeonLevels);

    /// <summary>
    /// Runs generation with the given parameters and returns the result.
    /// </summary>
    public static SphereDungeonGenerator.GenerationResult RunGeneration(
        SphereRegionShape? sphere = null,
        SessionConfig? config = null,
        int segSize = DefaultSegSize,
        int seed = DefaultSeed)
    {
        sphere ??= CreateSphere();
        config ??= DefaultConfig();
        return SphereDungeonGenerator.Generate(sphere, config, segSize, seed);
    }
}

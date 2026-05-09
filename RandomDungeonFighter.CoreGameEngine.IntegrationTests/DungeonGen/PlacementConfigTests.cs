using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates placement configuration parameters: MaxPlacementAttempts,
/// MinimumStructureSpacing, room spacing, and their effect on generation.
/// </summary>
[TestFixture]
public class PlacementConfigTests
{
    [Test]
    public void Generate_LowMaxPlacementAttempts_DoesNotCrash()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 10,
            MinRoomCount: 0,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 3,
            MaxCorridorLength: 10,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MaxPlacementAttempts: 1,
            MinDungeonLevels: 2,
            MaxDungeonLevels: 3);

        Assert.DoesNotThrow(() => RunGeneration(config: config),
            "MaxPlacementAttempts=1 should not crash (may produce fewer structures).");
    }

    [Test]
    public void Generate_LowMaxPlacementAttempts_ProducesValidResult()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 10,
            MinRoomCount: 0,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 3,
            MaxCorridorLength: 10,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MaxPlacementAttempts: 1,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 2);

        var result = RunGeneration(config: config);

        Assert.That(result.DigState, Is.Not.Null);
        Assert.That(result.Layout, Is.Not.Null);
        Assert.That(result.DigState.DugCount, Is.GreaterThan(0),
            "Even with low placement attempts, some voxels should be dug.");
    }

    [Test]
    public void Generate_HighStructureSpacing_DoesNotCrash()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 5,
            MinRoomCount: 0,
            MinRoomSize: 3,
            MaxRoomSize: 6,
            MinCorridorLength: 3,
            MaxCorridorLength: 10,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinimumStructureSpacing: 10,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 2);

        Assert.DoesNotThrow(() => RunGeneration(config: config),
            "High MinimumStructureSpacing should not crash (may produce fewer structures).");
    }

    [Test]
    public void Generate_HighStructureSpacing_ProducesFewerStructures()
    {
        var sphere = CreateSphere(radius: 10.0);

        var normalConfig = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 15,
            MinRoomCount: 1,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 3,
            MaxCorridorLength: 10,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinimumStructureSpacing: 1,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 1);

        var spacedConfig = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 15,
            MinRoomCount: 1,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 3,
            MaxCorridorLength: 10,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinimumStructureSpacing: 15,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 1);

        var normalResult = RunGeneration(sphere: sphere, config: normalConfig);
        var spacedResult = RunGeneration(sphere: sphere, config: spacedConfig);

        var normalStructures = normalResult.Layout.Rooms.Count + normalResult.Layout.Corridors.Count;
        var spacedStructures = spacedResult.Layout.Rooms.Count + spacedResult.Layout.Corridors.Count;

        Assert.That(spacedStructures, Is.LessThanOrEqualTo(normalStructures),
            "Higher structure spacing should produce fewer or equal structures.");
    }

    [Test]
    public void Generate_MinRoomSpacingEqualsMax_DoesNotCrash()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 8,
            MinRoomCount: 1,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinRoomSpacing: 10,
            MaxRoomSpacing: 10,
            MinCorridorLength: 3,
            MaxCorridorLength: 10,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinDungeonLevels: 2,
            MaxDungeonLevels: 3);

        Assert.DoesNotThrow(() => RunGeneration(config: config),
            "MinRoomSpacing == MaxRoomSpacing should not crash.");
    }

    [Test]
    public void Generate_ZeroPlacementAttempts_DoesNotCrash()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 5,
            MinRoomCount: 0,
            MinRoomSize: 3,
            MaxRoomSize: 6,
            MinCorridorLength: 2,
            MaxCorridorLength: 8,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MaxPlacementAttempts: 0,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 1);

        Assert.DoesNotThrow(() => RunGeneration(config: config),
            "MaxPlacementAttempts=0 should not crash.");
    }

    [Test]
    public void Generate_LargeRoomSizes_DoesNotCrash()
    {
        var sphere = CreateSphere(radius: 15.0);
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 5,
            MinRoomCount: 1,
            MinRoomSize: 15,
            MaxRoomSize: 25,
            MinCorridorLength: 3,
            MaxCorridorLength: 10,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 2);

        Assert.DoesNotThrow(() => RunGeneration(sphere: sphere, config: config),
            "Large room sizes should not crash.");
    }

    [Test]
    public void Generate_MinRoomSizeExceedsMax_DoesNotCrash()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 5,
            MinRoomCount: 0,
            MinRoomSize: 12,
            MaxRoomSize: 4,
            MinCorridorLength: 3,
            MaxCorridorLength: 10,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 2);

        Assert.DoesNotThrow(() => RunGeneration(config: config),
            "MinRoomSize > MaxRoomSize should not crash.");
    }
}

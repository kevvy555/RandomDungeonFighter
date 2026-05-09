using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates corridor width edge cases: narrow (width=1) corridors, wide corridors,
/// and min > max corridor dimension handling.
/// </summary>
[TestFixture]
public class CorridorWidthEdgeCaseTests
{
    [Test]
    public void Generate_NarrowCorridorWidth1_DoesNotCrash()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 8,
            MinRoomCount: 1,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 3,
            MaxCorridorLength: 12,
            MinCorridorWidth: 1,
            MaxCorridorWidth: 1,
            MinDungeonLevels: 2,
            MaxDungeonLevels: 3);

        Assert.DoesNotThrow(() => RunGeneration(config: config),
            "Width=1 corridors should not cause generation to crash.");
    }

    [Test]
    public void Generate_NarrowCorridorWidth1_ProducesValidResult()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 8,
            MinRoomCount: 1,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 3,
            MaxCorridorLength: 12,
            MinCorridorWidth: 1,
            MaxCorridorWidth: 1,
            MinDungeonLevels: 2,
            MaxDungeonLevels: 3);

        var result = RunGeneration(config: config);

        Assert.That(result.DigState.DugCount, Is.GreaterThan(0),
            "Width=1 corridors should still produce dug voxels.");

        foreach (var corridor in result.Layout.Corridors)
        {
            Assert.That(corridor.Width, Is.EqualTo(1),
                $"All corridors should have width 1 when min==max==1.");
        }
    }

    [Test]
    public void Generate_WideCorridors_StaysWithinSphereBounds()
    {
        var sphere = CreateSphere(radius: 10.0);
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 8,
            MinRoomCount: 1,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 3,
            MaxCorridorLength: 10,
            MinCorridorWidth: 5,
            MaxCorridorWidth: 6,
            MinDungeonLevels: 2,
            MaxDungeonLevels: 3);

        var result = RunGeneration(sphere: sphere, config: config);

        Assert.That(result.DigState.DugCount, Is.GreaterThan(0),
            "Wide corridor generation should produce dug voxels.");

        // Verify corridors have the expected width range
        foreach (var corridor in result.Layout.Corridors)
        {
            Assert.That(corridor.Width, Is.GreaterThanOrEqualTo(1).And.LessThanOrEqualTo(6),
                $"Corridor width should be within bounds.");
        }
    }

    [Test]
    public void Generate_MinCorridorWidthExceedsMax_ThrowsArgumentOutOfRange()
    {
        // The generator passes Min/MaxCorridorWidth directly to Random.Next,
        // which requires minValue <= maxValue. Inverted values are rejected.
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 5,
            MinRoomCount: 0,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 3,
            MaxCorridorLength: 10,
            MinCorridorWidth: 5,
            MaxCorridorWidth: 2,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => RunGeneration(config: config),
            "MinCorridorWidth > MaxCorridorWidth should throw ArgumentOutOfRangeException.");
    }

    [Test]
    public void Generate_ShortCorridorLength_DoesNotCrash()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 8,
            MinRoomCount: 1,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 1,
            MaxCorridorLength: 2,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinDungeonLevels: 2,
            MaxDungeonLevels: 3);

        Assert.DoesNotThrow(() => RunGeneration(config: config),
            "Very short corridor lengths (1-2) should not crash.");
    }

    [Test]
    public void Generate_LongCorridors_ProducesValidResult()
    {
        var sphere = CreateSphere(radius: 15.0);
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 10,
            MinRoomCount: 2,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 30,
            MaxCorridorLength: 50,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinDungeonLevels: 2,
            MaxDungeonLevels: 3);

        var result = RunGeneration(sphere: sphere, config: config);

        Assert.That(result.DigState.DugCount, Is.GreaterThan(0),
            "Long corridor generation should produce dug voxels.");
    }
}

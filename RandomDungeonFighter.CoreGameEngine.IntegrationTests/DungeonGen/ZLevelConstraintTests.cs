using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates that MinLevel / MaxLevel Z-slice constraints are respected
/// and that extreme Z-range configurations do not crash.
/// </summary>
[TestFixture]
public class ZLevelConstraintTests
{
    [Test]
    public void Generate_NarrowZBand_LevelsWithinBounds()
    {
        // Narrow Z range: only 10 tile Z band near centre
        var sphere = CreateSphere(radius: 5.0);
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
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinLevel: 5,
            MaxLevel: 15,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 3);

        var result = RunGeneration(sphere: sphere, config: config);

        foreach (var level in result.Layout.Levels)
        {
            Assert.That(level.AbsZ, Is.GreaterThanOrEqualTo(config.MinLevel),
                $"Level {level.Index} AbsZ={level.AbsZ} is below MinLevel={config.MinLevel}.");
            Assert.That(level.AbsZ, Is.LessThanOrEqualTo(config.MaxLevel),
                $"Level {level.Index} AbsZ={level.AbsZ} exceeds MaxLevel={config.MaxLevel}.");
        }
    }

    [Test]
    public void Generate_SingleTileZBand_DoesNotCrash()
    {
        // Extreme: MinLevel == MaxLevel effectively allows only 1 Z slice
        var sphere = CreateSphere(radius: 5.0);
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
            MinLevel: 8,
            MaxLevel: 9,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 1);

        Assert.DoesNotThrow(() => RunGeneration(sphere: sphere, config: config),
            "Generation should not crash with a 1-tile Z band.");
    }

    [Test]
    public void Generate_MinLevelEqualsMaxLevel_ProducesValidResult()
    {
        var sphere = CreateSphere(radius: 5.0);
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
            MinLevel: 8,
            MaxLevel: 8,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 1);

        var result = RunGeneration(sphere: sphere, config: config);

        Assert.That(result.DigState, Is.Not.Null);
        Assert.That(result.Layout, Is.Not.Null);
    }

    [Test]
    public void Generate_WideZRange_ProducesMoreLevelsThanNarrow()
    {
        var sphere = CreateSphere(radius: 10.0);

        var narrowConfig = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 10,
            MinRoomCount: 1,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 3,
            MaxCorridorLength: 12,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinLevel: 8,
            MaxLevel: 12,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 10);

        var wideConfig = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 10,
            MinRoomCount: 1,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 3,
            MaxCorridorLength: 12,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinLevel: -50,
            MaxLevel: 200,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 10);

        var narrowResult = RunGeneration(sphere: sphere, config: narrowConfig);
        var wideResult = RunGeneration(sphere: sphere, config: wideConfig);

        Assert.That(wideResult.Layout.Levels.Count,
            Is.GreaterThanOrEqualTo(narrowResult.Layout.Levels.Count),
            "A wider Z range should allow at least as many levels as a narrow one.");
    }

    [Test]
    public void Generate_ZBandOutsideSphere_ProducesEmptyOrMinimalResult()
    {
        // Place Z constraints entirely outside the sphere's Z extent
        // Sphere centred at 0.5 with radius 5 spans Z roughly [-4.5, 5.5] in world
        // In tiles: [-72, 88] with segSize=16
        // Set MinLevel/MaxLevel way outside
        var sphere = CreateSphere(radius: 5.0);
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 10,
            MinRoomCount: 0,
            MinRoomSize: 3,
            MaxRoomSize: 6,
            MinCorridorLength: 2,
            MaxCorridorLength: 8,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinLevel: 500,
            MaxLevel: 600,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 3);

        Assert.DoesNotThrow(() => RunGeneration(sphere: sphere, config: config),
            "Generation should not crash when Z band is outside the sphere.");
    }

    [Test]
    public void Generate_LargeLevelSpacing_ReducesLevelCount()
    {
        var sphere = CreateSphere(radius: 5.0);

        var smallSpacingConfig = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 8,
            MinRoomCount: 1,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 3,
            MaxCorridorLength: 10,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinLevelSpacing: 1,
            MaxLevelSpacing: 2,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 10);

        var largeSpacingConfig = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 8,
            MinRoomCount: 1,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 3,
            MaxCorridorLength: 10,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinLevelSpacing: 50,
            MaxLevelSpacing: 60,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 10);

        var smallResult = RunGeneration(sphere: sphere, config: smallSpacingConfig);
        var largeResult = RunGeneration(sphere: sphere, config: largeSpacingConfig);

        Assert.That(largeResult.Layout.Levels.Count,
            Is.LessThanOrEqualTo(smallResult.Layout.Levels.Count),
            "Large level spacing should produce fewer or equal levels than small spacing.");
    }
}

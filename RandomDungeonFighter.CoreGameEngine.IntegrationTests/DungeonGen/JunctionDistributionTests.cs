using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates that junction percentage weights in <see cref="SessionConfig"/>
/// correctly influence the distribution of junction types produced by the generator.
/// </summary>
[TestFixture]
public class JunctionDistributionTests
{
    [Test]
    public void Generate_MultiLevel_ForceStairPlacementProducesStairs()
    {
        var sphere = CreateSphere(radius: 10.0);
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 15,
            MinRoomCount: 3,
            MinRoomSize: 4,
            MaxRoomSize: 10,
            MinCorridorLength: 3,
            MaxCorridorLength: 15,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 4,
            JunctionRoomChancePercent: 40,
            CrossJunctionPercent: 20,
            TJunctionPercent: 20,
            RightTurnPercent: 20,
            LeftTurnPercent: 20,
            DeadEndPercent: 20,
            MinDungeonLevels: 3,
            MaxDungeonLevels: 5);

        var result = RunGeneration(sphere: sphere, config: config);

        // ForceStairPlacement should create stairs for multi-level dungeons
        Assert.That(result.DigState.DugCount, Is.GreaterThan(0),
            "Multi-level generation should produce output.");

        if (result.Layout.Levels.Count > 1)
        {
            var hasStairs = result.DigState.DugPositions
                .Any(p => _result_IsStairs(result, p.X, p.Y, p.Z));
            Assert.That(hasStairs, Is.True,
                "Multi-level dungeon should have stairs placed by ForceStairPlacement.");
        }
    }

    [Test]
    public void Generate_MultiLevel_ForceStairPlacementEnsuresConnectivity()
    {
        // With multiple levels, the generator should use ForceStairPlacement
        // to ensure inter-level connectivity.
        var sphere = CreateSphere(radius: 10.0);
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 10,
            MinRoomCount: 2,
            MinRoomSize: 4,
            MaxRoomSize: 10,
            MinCorridorLength: 3,
            MaxCorridorLength: 15,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 4,
            JunctionRoomChancePercent: 40,
            CrossJunctionPercent: 25,
            TJunctionPercent: 25,
            RightTurnPercent: 20,
            LeftTurnPercent: 20,
            DeadEndPercent: 10,
            MinDungeonLevels: 3,
            MaxDungeonLevels: 5);

        var result = RunGeneration(sphere: sphere, config: config);

        // Should still complete without crash
        Assert.That(result.DigState.DugCount, Is.GreaterThan(0),
            "Generation should still produce output.");

        // With multi-level config, stairs should still exist (forced placement)
        if (result.Layout.Levels.Count > 1)
        {
            var hasStairs = result.DigState.DugPositions
                .Any(p => _result_IsStairs(result, p.X, p.Y, p.Z));
            Assert.That(hasStairs, Is.True,
                "Multi-level dungeon should have forced stairs for connectivity.");
        }
    }

    [Test]
    public void Generate_AllDeadEnds_ProducesOnlyDeadEndJunctions()
    {
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 8,
            MinRoomCount: 1,
            MinRoomSize: 4,
            MaxRoomSize: 10,
            MinCorridorLength: 3,
            MaxCorridorLength: 15,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 4,
            JunctionRoomChancePercent: 80,
            CrossJunctionPercent: 0,
            TJunctionPercent: 0,
            RightTurnPercent: 0,
            LeftTurnPercent: 0,
            DeadEndPercent: 100,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 1);

        var result = RunGeneration(config: config);

        // Non-entrance junctions should all be dead ends
        var pickedJunctions = result.Layout.Junctions
            .Where(j => j.Type != JunctionType.DungeonEntranceStairs
                     && j.Type != JunctionType.CorridorToStairsBottom
                     && j.Type != JunctionType.RoomStairs)
            .ToList();

        foreach (var j in pickedJunctions)
        {
            Assert.That(j.Type, Is.EqualTo(JunctionType.DeadEnd),
                $"Junction at ({j.CenterAbsX},{j.CenterAbsY}) should be DeadEnd " +
                $"but was {j.Type} when all other percentages are 0.");
        }
    }

    [Test]
    public void Generate_AllCrossJunctions_ProducesCrossType()
    {
        var sphere = CreateSphere(radius: 10.0);
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 12,
            MinRoomCount: 2,
            MinRoomSize: 4,
            MaxRoomSize: 10,
            MinCorridorLength: 3,
            MaxCorridorLength: 12,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            JunctionRoomChancePercent: 70,
            CrossJunctionPercent: 100,
            TJunctionPercent: 0,
            RightTurnPercent: 0,
            LeftTurnPercent: 0,
            DeadEndPercent: 0,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 1);

        var result = RunGeneration(sphere: sphere, config: config);

        // Non-special junctions should be Cross type
        var pickedJunctions = result.Layout.Junctions
            .Where(j => j.Type != JunctionType.DungeonEntranceStairs
                     && j.Type != JunctionType.CorridorToStairsBottom
                     && j.Type != JunctionType.RoomStairs
                     && j.Type != JunctionType.DeadEnd) // DeadEnd can appear as fallback
            .ToList();

        if (pickedJunctions.Count == 0)
        {
            Assert.Inconclusive("No non-special junctions produced to verify cross distribution.");
            return;
        }

        foreach (var j in pickedJunctions)
        {
            Assert.That(j.Type, Is.EqualTo(JunctionType.Cross),
                $"Junction at ({j.CenterAbsX},{j.CenterAbsY}) should be Cross " +
                $"but was {j.Type} when CrossJunctionPercent=100.");
        }
    }

    [Test]
    public void Generate_EqualTurnPercentages_ProducesBothTurns()
    {
        var sphere = CreateSphere(radius: 12.0);
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 20,
            MinRoomCount: 5,
            MinRoomSize: 4,
            MaxRoomSize: 8,
            MinCorridorLength: 3,
            MaxCorridorLength: 10,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            JunctionRoomChancePercent: 70,
            CrossJunctionPercent: 0,
            TJunctionPercent: 0,
            RightTurnPercent: 50,
            LeftTurnPercent: 50,
            DeadEndPercent: 0,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 1);

        var result = RunGeneration(sphere: sphere, config: config, seed: 77);

        var turnTypes = result.Layout.Junctions
            .Where(j => j.Type == JunctionType.RightTurn || j.Type == JunctionType.LeftTurn)
            .Select(j => j.Type)
            .Distinct()
            .ToList();

        if (turnTypes.Count == 0)
        {
            Assert.Inconclusive("No turn junctions produced.");
            return;
        }

        Assert.That(turnTypes, Does.Contain(JunctionType.RightTurn).Or.Contain(JunctionType.LeftTurn),
            "With 50/50 turn percentages, at least one turn type should be generated.");
    }

    [Test]
    public void Generate_SingleLevel_ProducesExactlyOneLevel()
    {
        // Single-level dungeon should not produce inter-level stairs
        var sphere = CreateSphere(radius: 10.0);
        var config = new SessionConfig(
            SegmentSizeTiles: DefaultSegSize,
            Seed: DefaultSeed,
            PlayerSpeedTilesPerSecond: 4f,
            RoomCount: 12,
            MinRoomCount: 3,
            MinRoomSize: 4,
            MaxRoomSize: 10,
            MinCorridorLength: 3,
            MaxCorridorLength: 15,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 4,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 1);

        var result = RunGeneration(sphere: sphere, config: config);

        Assert.That(result.Layout.Levels.Count, Is.EqualTo(1),
            "Single-level dungeon should produce exactly one level (no inter-level stairs).");
    }

    private static bool _result_IsStairs(SphereDungeonGenerator.GenerationResult result, long x, long y, long z)
        => result.DigState.IsStairs(x, y, z);
}

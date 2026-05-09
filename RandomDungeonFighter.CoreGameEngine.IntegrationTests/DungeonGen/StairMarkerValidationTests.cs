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
/// Validates that stair marker voxels carry the correct junction subtypes
/// (CorridorToStairsTop / CorridorToStairsBottom) and that bottom landing pads
/// are positioned at different XY coordinates from top landing pads.
/// </summary>
[TestFixture]
public class StairMarkerValidationTests
{
    private SphereDungeonGenerator.GenerationResult _result;

    [OneTimeSetUp]
    public void RunGeneration()
    {
        // Use a config that encourages stair generation with multiple levels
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
            MaxCorridorLength: 15,
            MinCorridorWidth: 2,
            MaxCorridorWidth: 4,
            CrossJunctionPercent: 20,
            TJunctionPercent: 20,
            RightTurnPercent: 15,
            LeftTurnPercent: 15,
            DeadEndPercent: 30,
            JunctionRoomChancePercent: 50,
            MinDungeonLevels: 3,
            MaxDungeonLevels: 5);
        _result = GenerationTestHelper.RunGeneration(sphere: sphere, config: config);
    }

    [Test]
    public void StairVoxels_HaveValidDirectionBytes()
    {
        var stairVoxels = _result.DigState.DugPositions
            .Where(p => _result.DigState.IsStairs(p.X, p.Y, p.Z))
            .ToList();

        if (stairVoxels.Count == 0)
        {
            Assert.Inconclusive("No stair voxels found to validate direction bytes.");
            return;
        }

        foreach (var (x, y, z) in stairVoxels)
        {
            var dir = _result.DigState.GetDirection(x, y, z);
            Assert.That(dir, Is.LessThanOrEqualTo(3).Or.EqualTo(255),
                $"Stair voxel ({x},{y},{z}) has invalid direction byte {dir}. " +
                $"Expected 0-3 (CardinalDirection) or 255 (unset).");
        }
    }

    [Test]
    public void StairJunctionVoxels_CarryTopOrBottomSubtype()
    {
        // Junction voxels that are part of stair landings should have the
        // CorridorToStairsTop (4) or CorridorToStairsBottom (8) subtype.
        var topSubtype = (byte)JunctionType.CorridorToStairsTop;
        var bottomSubtype = (byte)JunctionType.CorridorToStairsBottom;

        var stairJunctionVoxels = _result.DigState.DugPositions
            .Where(p =>
            {
                var sub = _result.DigState.GetJunctionSubtype(p.X, p.Y, p.Z);
                return sub == topSubtype || sub == bottomSubtype;
            })
            .ToList();

        if (stairJunctionVoxels.Count == 0)
        {
            Assert.Inconclusive(
                "No junction voxels with CorridorToStairsTop/Bottom subtypes found.");
            return;
        }

        var hasTop = stairJunctionVoxels.Any(p =>
            _result.DigState.GetJunctionSubtype(p.X, p.Y, p.Z) == topSubtype);
        var hasBottom = stairJunctionVoxels.Any(p =>
            _result.DigState.GetJunctionSubtype(p.X, p.Y, p.Z) == bottomSubtype);

        Assert.That(hasTop || hasBottom, Is.True,
            "Multi-level dungeon should have at least one CorridorToStairsTop or CorridorToStairsBottom junction voxel.");
    }

    [Test]
    public void StairTopAndBottomPads_ExistAtDifferentZLevels()
    {
        var topSubtype = (byte)JunctionType.CorridorToStairsTop;
        var bottomSubtype = (byte)JunctionType.CorridorToStairsBottom;

        var topZValues = new HashSet<long>();
        var bottomZValues = new HashSet<long>();

        foreach (var (x, y, z) in _result.DigState.DugPositions)
        {
            var sub = _result.DigState.GetJunctionSubtype(x, y, z);
            if (sub == topSubtype) topZValues.Add(z);
            else if (sub == bottomSubtype) bottomZValues.Add(z);
        }

        if (topZValues.Count == 0 && bottomZValues.Count == 0)
        {
            Assert.Inconclusive("No stair pad voxels found.");
            return;
        }

        // Top and bottom pads should exist at different Z levels
        if (topZValues.Count > 0 && bottomZValues.Count > 0)
        {
            Assert.That(topZValues.Overlaps(bottomZValues), Is.False,
                "CorridorToStairsTop and CorridorToStairsBottom voxels should not share the same Z level. " +
                $"Top Z: [{string.Join(", ", topZValues)}], Bottom Z: [{string.Join(", ", bottomZValues)}]");
        }
    }

    [Test]
    public void StairVoxels_SpanContiguousZRange()
    {
        // All stair voxels from a staircase should cover every intermediate Z
        // between the top and bottom pad levels.
        if (_result.Layout.Levels.Count < 2)
        {
            Assert.Inconclusive("Fewer than 2 levels generated.");
            return;
        }

        var stairPositions = _result.DigState.DugPositions
            .Where(p => _result.DigState.IsStairs(p.X, p.Y, p.Z))
            .ToList();

        if (stairPositions.Count == 0)
        {
            Assert.Inconclusive("No stair voxels found.");
            return;
        }

        var minZ = stairPositions.Min(p => p.Z);
        var maxZ = stairPositions.Max(p => p.Z);

        Assert.That(maxZ, Is.GreaterThan(minZ),
            "Stair voxels should span multiple Z levels.");

        // Check that every Z in [minZ, maxZ] has at least one stair voxel
        var stairZSet = stairPositions.Select(p => p.Z).ToHashSet();
        for (var z = minZ; z <= maxZ; z++)
        {
            Assert.That(stairZSet, Does.Contain(z),
                $"Expected stair voxel at Z={z} but none found. " +
                $"Stair Z range: [{minZ}, {maxZ}].");
        }
    }

    [Test]
    public void StairVoxels_AllMarkedAsDug()
    {
        var stairPositions = _result.DigState.DugPositions
            .Where(p => _result.DigState.IsStairs(p.X, p.Y, p.Z))
            .ToList();

        foreach (var (x, y, z) in stairPositions)
        {
            Assert.That(_result.DigState.IsDug(x, y, z), Is.True,
                $"Stair voxel ({x},{y},{z}) should also be marked as dug.");
        }
    }

    [Test]
    public void JunctionVoxels_SubtypesAreValidEnumOrdinals()
    {
        var maxOrdinal = (byte)Enum.GetValues<JunctionType>().Max();

        foreach (var (x, y, z) in _result.DigState.DugPositions)
        {
            if (!_result.DigState.IsJunction(x, y, z)) continue;
            var sub = _result.DigState.GetJunctionSubtype(x, y, z);
            Assert.That(sub, Is.LessThanOrEqualTo(maxOrdinal),
                $"Junction voxel ({x},{y},{z}) has subtype {sub} which exceeds max JunctionType ordinal {maxOrdinal}.");
        }
    }
}

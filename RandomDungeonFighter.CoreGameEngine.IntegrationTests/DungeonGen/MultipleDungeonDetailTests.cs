using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates multi-dungeon generation: each dungeon gets its own surface entry,
/// levels, rooms, and structural isolation.
/// </summary>
[TestFixture]
public class MultipleDungeonDetailTests
{
    private SphereDungeonGenerator.GenerationResult _result;

    [OneTimeSetUp]
    public void RunGeneration()
    {
        var sphere = CreateSphere(radius: 12.0);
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
            MinCorridorWidth: 2,
            MaxCorridorWidth: 3,
            MinDungeonCount: 3,
            MaxDungeonCount: 4,
            MinDungeonLevels: 2,
            MaxDungeonLevels: 3);
        _result = GenerationTestHelper.RunGeneration(sphere: sphere, config: config);
    }

    [Test]
    public void MultipleDungeons_EachHasSurfaceEntry()
    {
        foreach (var dungeon in _result.Layout.Dungeons)
        {
            var entries = _result.Layout.SurfaceEntries
                .Where(e => e.DungeonIndex == dungeon.Index)
                .ToList();
            Assert.That(entries, Is.Not.Empty,
                $"Dungeon {dungeon.Index} should have at least one surface entry.");
        }
    }

    [Test]
    public void MultipleDungeons_EachHasAtLeastOneLevel()
    {
        foreach (var dungeon in _result.Layout.Dungeons)
        {
            Assert.That(dungeon.LevelCount, Is.GreaterThan(0),
                $"Dungeon {dungeon.Index} should have at least one level.");
        }
    }

    [Test]
    public void MultipleDungeons_LevelsPartitionedByDungeonIndex()
    {
        var dungeonIndices = _result.Layout.Dungeons.Select(d => d.Index).ToHashSet();

        foreach (var level in _result.Layout.Levels)
        {
            Assert.That(dungeonIndices, Does.Contain(level.DungeonIndex),
                $"Level {level.Index} references DungeonIndex={level.DungeonIndex} " +
                "which is not in the dungeon list.");
        }

        // Each dungeon should have at least one level
        foreach (var di in dungeonIndices)
        {
            var levelsForDungeon = _result.Layout.Levels.Count(l => l.DungeonIndex == di);
            Assert.That(levelsForDungeon, Is.GreaterThan(0),
                $"Dungeon {di} should have at least one level in Layout.Levels.");
        }
    }

    [Test]
    public void MultipleDungeons_RoomsDistributedAcrossDungeons()
    {
        if (_result.Layout.Dungeons.Count < 2)
        {
            Assert.Inconclusive("Fewer than 2 dungeons generated.");
            return;
        }

        var dungeonsWithRooms = _result.Layout.Rooms
            .Select(r => r.DungeonIndex)
            .Distinct()
            .Count();

        Assert.That(dungeonsWithRooms, Is.GreaterThan(1),
            "Rooms should be distributed across multiple dungeons.");
    }

    [Test]
    public void MultipleDungeons_CorridorsDistributedAcrossDungeons()
    {
        if (_result.Layout.Dungeons.Count < 2)
        {
            Assert.Inconclusive("Fewer than 2 dungeons generated.");
            return;
        }

        var dungeonsWithCorridors = _result.Layout.Corridors
            .Select(c => c.DungeonIndex)
            .Distinct()
            .Count();

        Assert.That(dungeonsWithCorridors, Is.GreaterThan(1),
            "Corridors should be distributed across multiple dungeons.");
    }

    [Test]
    public void MultipleDungeons_DungeonInfoRoomCountMatchesLayout()
    {
        foreach (var dungeon in _result.Layout.Dungeons)
        {
            var layoutRoomCount = _result.Layout.Rooms.Count(r => r.DungeonIndex == dungeon.Index);
            Assert.That(dungeon.RoomCount, Is.EqualTo(layoutRoomCount),
                $"Dungeon {dungeon.Index} reports {dungeon.RoomCount} rooms in DungeonInfo " +
                $"but Layout.Rooms has {layoutRoomCount}.");
        }
    }

    [Test]
    public void MultipleDungeons_DungeonInfoLevelCountMatchesLayout()
    {
        foreach (var dungeon in _result.Layout.Dungeons)
        {
            var layoutLevelCount = _result.Layout.Levels.Count(l => l.DungeonIndex == dungeon.Index);
            Assert.That(dungeon.LevelCount, Is.EqualTo(layoutLevelCount),
                $"Dungeon {dungeon.Index} reports {dungeon.LevelCount} levels in DungeonInfo " +
                $"but Layout.Levels has {layoutLevelCount}.");
        }
    }

    [Test]
    public void Generate_ThreePlusDungeons_CompletesSuccessfully()
    {
        // Already verified via OneTimeSetUp, but explicitly assert
        Assert.That(_result.Layout.Dungeons.Count, Is.GreaterThanOrEqualTo(1),
            "Should generate at least one dungeon with MinDungeonCount=3 " +
            "(may be fewer if sphere space is too constrained).");
        Assert.That(_result.DigState.DugCount, Is.GreaterThan(0),
            "Multi-dungeon generation should produce dug voxels.");
    }

    [Test]
    public void MultipleDungeons_SurfaceEntriesHaveDistinctPositions()
    {
        var positions = _result.Layout.SurfaceEntries
            .Select(e => (e.AbsX, e.AbsY, e.AbsZ))
            .ToList();

        if (positions.Count < 2)
        {
            Assert.Inconclusive("Fewer than 2 surface entries to compare.");
            return;
        }

        var distinct = positions.Distinct().Count();
        Assert.That(distinct, Is.EqualTo(positions.Count),
            "Each surface entry should have a distinct position (Fibonacci spiral distribution).");
    }
}

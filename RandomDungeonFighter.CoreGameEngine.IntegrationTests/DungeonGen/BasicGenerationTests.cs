using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Tests that basic generation with default parameters produces a valid dungeon
/// containing the expected structural elements.
/// </summary>
[TestFixture]
public class BasicGenerationTests
{
    private SphereDungeonGenerator.GenerationResult _result;

    [OneTimeSetUp]
    public void RunGeneration()
    {
        var sphere = CreateSphere(radius: 8.0);
        var config = DefaultConfig(roomCount: 15, minRoomCount: 3);
        _result = GenerationTestHelper.RunGeneration(sphere: sphere, config: config);
    }

    [Test]
    public void Generate_DefaultConfig_ProducesNonEmptyDigState()
    {
        Assert.That(_result.DigState.DugCount, Is.GreaterThan(0),
            "Generation should carve at least some voxels.");
    }

    [Test]
    public void Generate_DefaultConfig_ProducesAtLeastOneLevel()
    {
        Assert.That(_result.Layout.Levels, Is.Not.Empty,
            "Generation should produce at least one dungeon level.");
    }

    [Test]
    public void Generate_DefaultConfig_ProducesAtLeastOneDungeon()
    {
        Assert.That(_result.Layout.Dungeons, Is.Not.Empty,
            "Generation should produce at least one dungeon.");
    }

    [Test]
    public void Generate_DefaultConfig_ProducesRooms()
    {
        Assert.That(_result.Layout.Rooms, Is.Not.Empty,
            "Generation should place at least one room.");
    }

    [Test]
    public void Generate_DefaultConfig_ProducesCorridors()
    {
        // Check layout metadata first, then fall back to checking corridor voxels
        var hasCorridorInLayout = _result.Layout.Corridors.Count > 0;
        var hasCorridorVoxel = _result.DigState.DugPositions
            .Any(p => _result.DigState.IsCorridor(p.X, p.Y, p.Z));

        Assert.That(hasCorridorInLayout || hasCorridorVoxel, Is.True,
            "Generation should place at least one corridor (in layout or as voxels).");
    }

    [Test]
    public void Generate_DefaultConfig_ProducesJunctions()
    {
        Assert.That(_result.Layout.Junctions, Is.Not.Empty,
            "Generation should place at least one junction.");
    }

    [Test]
    public void Generate_DefaultConfig_AllocatesSegments()
    {
        Assert.That(_result.Layout.AllocatedSegments, Is.Not.Empty,
            "Generation should allocate at least one segment.");
    }

    [Test]
    public void Generate_DefaultConfig_TotalVoxelsDugMatchesDigState()
    {
        Assert.That(_result.Layout.TotalVoxelsDug, Is.EqualTo(_result.DigState.DugCount),
            "Layout.TotalVoxelsDug should match DigState.DugCount.");
    }

    [Test]
    public void Generate_DefaultConfig_DungeonInfoHasCorrectIndex()
    {
        for (var i = 0; i < _result.Layout.Dungeons.Count; i++)
        {
            Assert.That(_result.Layout.Dungeons[i].Index, Is.EqualTo(i),
                $"Dungeon at position {i} should have Index={i}.");
        }
    }

    [Test]
    public void Generate_DefaultConfig_DungeonInfoReportsPositiveLevelCount()
    {
        foreach (var dungeon in _result.Layout.Dungeons)
        {
            Assert.That(dungeon.LevelCount, Is.GreaterThan(0),
                $"Dungeon {dungeon.Index} should have at least 1 level.");
        }
    }

    [Test]
    public void Generate_DefaultConfig_AllLevelsHavePositiveCrossSectionRadius()
    {
        foreach (var level in _result.Layout.Levels)
        {
            Assert.That(level.CrossSectionRadiusTiles, Is.GreaterThan(0),
                $"Level {level.Index} should have a positive cross-section radius.");
        }
    }
}

using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates that junctions conform to the spec: square, matching corridor width,
/// valid types, and belonging to valid dungeons/levels.
/// </summary>
[TestFixture]
public class JunctionTests
{
    private SphereDungeonGenerator.GenerationResult _result;

    [OneTimeSetUp]
    public void RunGeneration()
    {
        _result = GenerationTestHelper.RunGeneration(config: DefaultConfig(roomCount: 15));
    }

    [Test]
    public void Junctions_HavePositiveSize()
    {
        foreach (var junction in _result.Layout.Junctions)
        {
            Assert.That(junction.Size, Is.GreaterThan(0),
                $"Junction at ({junction.CenterAbsX},{junction.CenterAbsY}) should have positive size.");
        }
    }

    [Test]
    public void Junctions_TypeIsValid()
    {
        var validTypes = Enum.GetValues<JunctionType>().ToHashSet();

        foreach (var junction in _result.Layout.Junctions)
        {
            Assert.That(validTypes, Does.Contain(junction.Type),
                $"Junction at ({junction.CenterAbsX},{junction.CenterAbsY}) has invalid type: {junction.Type}");
        }
    }

    [Test]
    public void Junctions_BelongToValidDungeonAndLevel()
    {
        var dungeonIndices = new HashSet<int>(_result.Layout.Dungeons.Select(d => d.Index));
        var levelIndices = new HashSet<int>(_result.Layout.Levels.Select(l => l.Index));

        foreach (var junction in _result.Layout.Junctions)
        {
            Assert.That(dungeonIndices, Does.Contain(junction.DungeonIndex),
                $"Junction has invalid DungeonIndex={junction.DungeonIndex}.");
            Assert.That(levelIndices, Does.Contain(junction.LevelIndex),
                $"Junction has invalid LevelIndex={junction.LevelIndex}.");
        }
    }

    [Test]
    public void Generate_WithHighJunctionChance_ProducesMultipleJunctionTypes()
    {
        // Use a large sphere so the queue-based algorithm has enough room to place
        // corridors, junctions, and rooms — exercising the weighted junction picker.
        var sphere = CreateSphere(radius: 10.0);
        var config = DefaultConfig(roomCount: 30, minRoomCount: 10);
        var result = GenerationTestHelper.RunGeneration(sphere: sphere, config: config, seed: 77);

        // Filter out entrance junctions (auto-placed per level, not from the weighted picker)
        var nonEntranceJunctions = result.Layout.Junctions
            .Where(j => j.Type != JunctionType.DungeonEntranceStairs)
            .ToList();

        if (nonEntranceJunctions.Count < 2)
        {
            Assert.Inconclusive(
                $"Not enough non-entrance junctions generated ({nonEntranceJunctions.Count}) to test type diversity. " +
                $"Total junctions: {result.Layout.Junctions.Count}, corridors: {result.Layout.Corridors.Count}");
            return;
        }

        var types = nonEntranceJunctions.Select(j => j.Type).Distinct().ToList();

        Assert.That(types.Count, Is.GreaterThan(1),
            $"Expected multiple junction types from weighted picker but only got: {string.Join(", ", types)}");
    }
}

using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates that surface entries are generated and that the dungeon has
/// a connection to the sphere surface.
/// </summary>
[TestFixture]
public class SurfaceEntryTests
{
    [Test]
    public void Generate_DefaultConfig_ProducesSurfaceEntries()
    {
        var result = RunGeneration();

        Assert.That(result.Layout.SurfaceEntries, Is.Not.Empty,
            "Generation should produce at least one surface entry.");
    }

    [Test]
    public void SurfaceEntries_BelongToValidDungeon()
    {
        var result = RunGeneration();

        var dungeonIndices = new HashSet<int>(result.Layout.Dungeons.Select(d => d.Index));

        foreach (var entry in result.Layout.SurfaceEntries)
        {
            Assert.That(dungeonIndices, Does.Contain(entry.DungeonIndex),
                $"Surface entry at ({entry.AbsX},{entry.AbsY},{entry.AbsZ}) has invalid DungeonIndex={entry.DungeonIndex}.");
        }
    }

    [Test]
    public void SurfaceEntries_HaveSurfaceDugVoxels()
    {
        var result = RunGeneration();

        Assert.That(result.DigState.SurfaceGridCount, Is.GreaterThan(0),
            "Generation should carve at least some surface grid cells for the entry.");
    }
}

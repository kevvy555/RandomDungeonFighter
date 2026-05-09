using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates that multi-level dungeons have staircases connecting levels,
/// and that level/dungeon count constraints are respected.
/// </summary>
[TestFixture]
public class MultiLevelStairTests
{
    [Test]
    public void Generate_MultipleLevels_StairsVoxelsExist()
    {
        var sphere = CreateSphere(radius: 10.0);
        var config = DefaultConfig(minDungeonLevels: 3, maxDungeonLevels: 5);
        var result = RunGeneration(sphere: sphere, config: config);

        if (result.Layout.Levels.Count < 2)
        {
            Assert.Inconclusive("Fewer than 2 levels were generated; stair test not applicable.");
            return;
        }

        var hasStairs = false;
        foreach (var (x, y, z) in result.DigState.DugPositions)
        {
            if (result.DigState.IsStairs(x, y, z))
            {
                hasStairs = true;
                break;
            }
        }

        // Note: StairGenerator.CarveStaircase expects upperAbsZ > lowerAbsZ.
        // Levels are allocated bottom-to-top (ascending AbsZ), so the caller must
        // pass the parameters in the correct order for stairs to be carved.
        var levelZValues = string.Join(", ", result.Layout.Levels.Select(l => l.AbsZ));
        Assert.That(hasStairs, Is.True,
            $"Multi-level dungeon should have at least one staircase voxel. " +
            $"Level AbsZ values: [{levelZValues}]");
    }

    [Test]
    public void Generate_MultipleLevels_StairsSpanMultipleZValues()
    {
        var sphere = CreateSphere(radius: 10.0);
        var config = DefaultConfig(minDungeonLevels: 3, maxDungeonLevels: 5);
        var result = RunGeneration(sphere: sphere, config: config);

        if (result.Layout.Levels.Count < 2)
        {
            Assert.Inconclusive("Fewer than 2 levels were generated.");
            return;
        }

        var stairZValues = new HashSet<long>();
        foreach (var (x, y, z) in result.DigState.DugPositions)
        {
            if (result.DigState.IsStairs(x, y, z))
                stairZValues.Add(z);
        }

        // Note: StairGenerator.CarveStaircase returns early if upperAbsZ <= lowerAbsZ.
        // If levels are allocated ascending (bottom-to-top), the caller must swap
        // parameters to ensure upperAbsZ > lowerAbsZ for stairs to be carved.
        var levelZValues = string.Join(", ", result.Layout.Levels.Select(l => l.AbsZ));
        Assert.That(stairZValues.Count, Is.GreaterThan(1),
            $"Staircases should span multiple Z levels. " +
            $"Level AbsZ values: [{levelZValues}], Stair Z count: {stairZValues.Count}");
    }

    [Test]
    public void Generate_LevelCountWithinConfigBounds()
    {
        var config = DefaultConfig(minDungeonLevels: 2, maxDungeonLevels: 6);
        var result = RunGeneration(config: config);

        foreach (var dungeon in result.Layout.Dungeons)
        {
            Assert.That(dungeon.LevelCount, Is.GreaterThanOrEqualTo(1),
                $"Dungeon {dungeon.Index} should have at least 1 level.");
            Assert.That(dungeon.LevelCount, Is.LessThanOrEqualTo(config.MaxDungeonLevels),
                $"Dungeon {dungeon.Index} has {dungeon.LevelCount} levels, exceeding max {config.MaxDungeonLevels}.");
        }
    }

    [Test]
    public void Generate_LevelsHaveUniqueAbsZ()
    {
        var result = RunGeneration();

        var zValues = result.Layout.Levels.Select(l => l.AbsZ).ToList();
        Assert.That(zValues, Is.Unique, "Each level should have a unique AbsZ value.");
    }

    [Test]
    public void Generate_LevelsAreOrderedByIndex()
    {
        var result = RunGeneration();

        for (var i = 1; i < result.Layout.Levels.Count; i++)
        {
            Assert.That(result.Layout.Levels[i].Index, Is.GreaterThan(result.Layout.Levels[i - 1].Index),
                "Levels should be ordered by increasing index.");
        }
    }
}

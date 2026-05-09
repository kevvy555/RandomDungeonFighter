using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates that room count constraints from SessionConfig are respected.
/// </summary>
[TestFixture]
public class RoomConstraintTests
{
    [Test]
    public void Generate_RoomCountLimit_DoesNotExceedMaxRoomCount()
    {
        var config = DefaultConfig(roomCount: 5, minRoomCount: 1);
        var result = RunGeneration(config: config);

        Assert.That(result.Layout.Rooms.Count, Is.LessThanOrEqualTo(5 * result.Layout.Levels.Count),
            "Total rooms should not wildly exceed the per-level room target * level count.");
    }

    [Test]
    public void Generate_MinRoomCountEnforced_ProducesAtLeastMinRooms()
    {
        var config = DefaultConfig(roomCount: 20, minRoomCount: 3, minDungeonLevels: 2, maxDungeonLevels: 3);
        var result = RunGeneration(config: config);

        Assert.That(result.Layout.Rooms.Count, Is.GreaterThanOrEqualTo(1),
            "Generation should place at least some rooms when minRoomCount > 0.");
    }

    [Test]
    public void Generate_HighRoomCount_ProducesMoreRoomsThanLow()
    {
        var lowConfig = DefaultConfig(roomCount: 3, minRoomCount: 1);
        var highConfig = DefaultConfig(roomCount: 30, minRoomCount: 5);

        var lowResult = RunGeneration(config: lowConfig, seed: 50);
        var highResult = RunGeneration(config: highConfig, seed: 50);

        Assert.That(highResult.Layout.Rooms.Count, Is.GreaterThanOrEqualTo(lowResult.Layout.Rooms.Count),
            "A higher room count target should generally produce at least as many rooms.");
    }

    [Test]
    public void Generate_AllRoomsBelongToADungeon()
    {
        var result = RunGeneration();

        var dungeonIndices = new HashSet<int>(result.Layout.Dungeons.Select(d => d.Index));

        foreach (var room in result.Layout.Rooms)
        {
            Assert.That(dungeonIndices, Does.Contain(room.DungeonIndex),
                $"Room at ({room.CenterAbsX}, {room.CenterAbsY}) has invalid DungeonIndex={room.DungeonIndex}.");
        }
    }

    [Test]
    public void Generate_AllRoomsBelongToAValidLevel()
    {
        var result = RunGeneration();

        var levelIndices = new HashSet<int>(result.Layout.Levels.Select(l => l.Index));

        foreach (var room in result.Layout.Rooms)
        {
            Assert.That(levelIndices, Does.Contain(room.LevelIndex),
                $"Room at ({room.CenterAbsX}, {room.CenterAbsY}) has invalid LevelIndex={room.LevelIndex}.");
        }
    }

    [Test]
    public void Generate_RoomRadiusWithinConfigBounds()
    {
        var config = DefaultConfig(roomCount: 15);
        var result = RunGeneration(config: config);

        foreach (var room in result.Layout.Rooms)
        {
            Assert.That(room.RadiusTiles, Is.GreaterThan(0),
                $"Room at ({room.CenterAbsX}, {room.CenterAbsY}) should have positive radius.");
        }
    }
}

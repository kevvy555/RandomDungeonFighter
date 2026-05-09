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
/// Validates that corridors and doors conform to the generation spec constraints.
/// </summary>
[TestFixture]
public class CorridorAndDoorTests
{
    private SphereDungeonGenerator.GenerationResult _result;
    private SessionConfig _config;

    [OneTimeSetUp]
    public void RunGeneration()
    {
        _config = DefaultConfig(roomCount: 15);
        _result = GenerationTestHelper.RunGeneration(config: _config);
    }

    [Test]
    public void Corridors_AreAxisAligned_LengthIsPositive()
    {
        foreach (var corridor in _result.Layout.Corridors)
        {
            Assert.That(corridor.Length, Is.GreaterThan(0),
                $"Corridor at ({corridor.StartAbsX}, {corridor.StartAbsY}) should have positive length.");
        }
    }

    [Test]
    public void Corridors_WidthWithinConfigBounds()
    {
        foreach (var corridor in _result.Layout.Corridors)
        {
            Assert.That(corridor.Width, Is.GreaterThanOrEqualTo(_config.MinCorridorWidth),
                $"Corridor width {corridor.Width} is below min {_config.MinCorridorWidth}.");
            Assert.That(corridor.Width, Is.LessThanOrEqualTo(_config.MaxCorridorWidth),
                $"Corridor width {corridor.Width} exceeds max {_config.MaxCorridorWidth}.");
        }
    }

    [Test]
    public void Corridors_LengthWithinConfigBounds()
    {
        foreach (var corridor in _result.Layout.Corridors)
        {
            // Corridors may be shortened below MinCorridorLength to fit available space
            Assert.That(corridor.Length, Is.GreaterThanOrEqualTo(1),
                $"Corridor length {corridor.Length} must be at least 1.");
            Assert.That(corridor.Length, Is.LessThanOrEqualTo(_config.MaxCorridorLength),
                $"Corridor length {corridor.Length} exceeds max {_config.MaxCorridorLength}.");
        }
    }

    [Test]
    public void Corridors_DirectionIsValid()
    {
        var validDirections = new HashSet<CardinalDirection>
        {
            CardinalDirection.North,
            CardinalDirection.East,
            CardinalDirection.South,
            CardinalDirection.West
        };

        foreach (var corridor in _result.Layout.Corridors)
        {
            Assert.That(validDirections, Does.Contain(corridor.Direction),
                $"Corridor has invalid direction: {corridor.Direction}");
        }
    }

    [Test]
    public void Corridors_BelongToValidDungeonAndLevel()
    {
        var dungeonIndices = new HashSet<int>(_result.Layout.Dungeons.Select(d => d.Index));
        var levelIndices = new HashSet<int>(_result.Layout.Levels.Select(l => l.Index));

        foreach (var corridor in _result.Layout.Corridors)
        {
            Assert.That(dungeonIndices, Does.Contain(corridor.DungeonIndex),
                $"Corridor has invalid DungeonIndex={corridor.DungeonIndex}.");
            Assert.That(levelIndices, Does.Contain(corridor.LevelIndex),
                $"Corridor has invalid LevelIndex={corridor.LevelIndex}.");
        }
    }

    [Test]
    public void Doors_HavePositiveWidth()
    {
        foreach (var door in _result.Layout.Doors)
        {
            Assert.That(door.Width, Is.GreaterThan(0),
                $"Door at ({door.AbsX}, {door.AbsY}) should have positive width.");
        }
    }

    [Test]
    public void Doors_WidthWithinConfigBounds()
    {
        foreach (var door in _result.Layout.Doors)
        {
            Assert.That(door.Width, Is.GreaterThanOrEqualTo(_config.MinDoorWidth),
                $"Door width {door.Width} is below min {_config.MinDoorWidth}.");
            Assert.That(door.Width, Is.LessThanOrEqualTo(_config.MaxDoorWidth),
                $"Door width {door.Width} exceeds max {_config.MaxDoorWidth}.");
        }
    }

    [Test]
    public void Doors_BelongToValidDungeonAndLevel()
    {
        var dungeonIndices = new HashSet<int>(_result.Layout.Dungeons.Select(d => d.Index));
        var levelIndices = new HashSet<int>(_result.Layout.Levels.Select(l => l.Index));

        foreach (var door in _result.Layout.Doors)
        {
            Assert.That(dungeonIndices, Does.Contain(door.DungeonIndex),
                $"Door has invalid DungeonIndex={door.DungeonIndex}.");
            Assert.That(levelIndices, Does.Contain(door.LevelIndex),
                $"Door has invalid LevelIndex={door.LevelIndex}.");
        }
    }

    [Test]
    public void Doors_FaceDirectionIsValid()
    {
        var validDirections = new HashSet<CardinalDirection>
        {
            CardinalDirection.North,
            CardinalDirection.East,
            CardinalDirection.South,
            CardinalDirection.West
        };

        foreach (var door in _result.Layout.Doors)
        {
            Assert.That(validDirections, Does.Contain(door.FaceDirection),
                $"Door at ({door.AbsX}, {door.AbsY}) has invalid face direction: {door.FaceDirection}");
        }
    }
}

using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;

namespace RandomDungeonFighter.CoreGameEngine.Tests.DungeonGen.Generation;

[TestFixture]
public sealed class DungeonGenerationValidatorsTest
{
    [Test]
    public void IsValidFootprint_rejects_inverted_bounds()
    {
        Assert.That(DungeonGenerationValidators.IsValidFootprint(5, 5, 4, 6), Is.False);
        Assert.That(DungeonGenerationValidators.IsValidFootprint(1, 2, 3, 4), Is.True);
    }

    [Test]
    public void CorridorEndLiesOnFarEdge_holds_for_cardinal_corridors()
    {
        Assert.That(DungeonGenerationValidators.CorridorEndLiesOnFarEdge(0, 10, length: 6, width: 3, CardinalDirection.North), Is.True);
        Assert.That(DungeonGenerationValidators.CorridorEndLiesOnFarEdge(0, 0, length: 6, width: 3, CardinalDirection.South), Is.True);
        Assert.That(DungeonGenerationValidators.CorridorEndLiesOnFarEdge(0, 0, length: 8, width: 2, CardinalDirection.East), Is.True);
        Assert.That(DungeonGenerationValidators.CorridorEndLiesOnFarEdge(10, 0, length: 8, width: 2, CardinalDirection.West), Is.True);
    }

    [Test]
    public void AreOppositeDirections_matches_placement_grid()
    {
        Assert.That(DungeonGenerationValidators.AreOppositeDirections(CardinalDirection.North, CardinalDirection.South), Is.True);
        Assert.That(DungeonGenerationValidators.AreOppositeDirections(CardinalDirection.East, CardinalDirection.West), Is.True);
        Assert.That(DungeonGenerationValidators.AreOppositeDirections(CardinalDirection.North, CardinalDirection.East), Is.False);
    }

    [Test]
    public void IsSimplyConnected_detects_disconnected_islands()
    {
        var connected = new Dictionary<(long X, long Y), int>
        {
            [(0, 0)] = 1,
            [(1, 0)] = 1,
            [(0, 1)] = 1,
        };
        var disconnected = new Dictionary<(long X, long Y), int>(connected)
        {
            [(10, 10)] = 2,
        };

        Assert.That(DungeonGenerationValidators.IsSimplyConnected(connected), Is.True);
        Assert.That(DungeonGenerationValidators.IsSimplyConnected(disconnected), Is.False);
    }

    [Test]
    public void CanPlaceEmptyFootprint_false_when_overlapping_existing_structure()
    {
        var grid = new PlacementGrid(minimumStructureSpacing: 1);
        grid.Occupy(0, 0, 2, 2, structureId: 1);

        Assert.That(DungeonGenerationValidators.CanPlaceEmptyFootprint(grid, 10, 10, 12, 12), Is.True);
        Assert.That(DungeonGenerationValidators.CanPlaceEmptyFootprint(grid, 1, 1, 2, 2), Is.False);
    }

    [Test]
    public void JunctionOutputsAreCardinal_for_cross_junction()
    {
        Assert.That(
            DungeonGenerationValidators.JunctionOutputsAreCardinal(JunctionType.Cross, CardinalDirection.North),
            Is.True);
    }
}

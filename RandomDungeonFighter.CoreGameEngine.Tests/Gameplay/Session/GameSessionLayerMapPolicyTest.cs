using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionLayerMapPolicyTest
{
    [Test]
    public void ComputeTargetLayer_clamps_to_valid_range()
    {
        Assert.That(GameSessionLayerMapPolicy.ComputeTargetLayer(2, 5, totalLayers: 4), Is.EqualTo(3));
        Assert.That(GameSessionLayerMapPolicy.ComputeTargetLayer(0, -3, 4), Is.EqualTo(0));
    }

    [Test]
    public void CanDescendToLayer_blocks_ascending_past_exposed_depth()
    {
        Assert.That(GameSessionLayerMapPolicy.CanDescendToLayer(delta: 1, targetLayer: 3, exposedDepthAtTile: 1), Is.False);
        Assert.That(GameSessionLayerMapPolicy.CanDescendToLayer(delta: -1, targetLayer: 0, exposedDepthAtTile: 1), Is.True);
    }

    [Test]
    public void ApplyBrokenRockWalkable_makes_tile_walkable_floor()
    {
        var tile = new Tile { GridX = 1, GridY = 2, LayerDepth = 0, TileType = TileType.Wall, IsWalkable = false };
        GameSessionLayerMapPolicy.ApplyBrokenRockWalkable(tile);
        Assert.That(tile.IsWalkable, Is.True);
        Assert.That(tile.ObjectType, Is.EqualTo(GameSessionLayerMapPolicy.BrokenRockObjectType));
        Assert.That(tile.TileType, Is.EqualTo(TileType.Floor));
    }

    [Test]
    public void CreateTileFromDensitySample_wall_vs_floor()
    {
        var wall = GameSessionLayerMapPolicy.CreateTileFromDensitySample(0, 0, 1, tileVariant: 2, densitySample: 1f);
        var floor = GameSessionLayerMapPolicy.CreateTileFromDensitySample(0, 0, 1, 2, densitySample: -1f);
        Assert.That(wall.TileType, Is.EqualTo(TileType.Wall));
        Assert.That(floor.TileType, Is.EqualTo(TileType.Floor));
        Assert.That(wall.IsWalkable, Is.False);
        Assert.That(floor.IsWalkable, Is.True);
    }

    [Test]
    public void TryGetNextExposedLayer_false_at_bottom()
    {
        Assert.That(
            GameSessionLayerMapPolicy.TryGetNextExposedLayer(3, totalLayers: 4, out _),
            Is.False);
        Assert.That(
            GameSessionLayerMapPolicy.TryGetNextExposedLayer(1, 4, out var next),
            Is.True);
        Assert.That(next, Is.EqualTo(2));
    }

    [Test]
    public void IsFloorAttackAdjacent_allows_diagonal_neighbour()
    {
        Assert.That(GameSessionLayerMapPolicy.IsFloorAttackAdjacent(5, 6, 4, 5), Is.True);
        Assert.That(GameSessionLayerMapPolicy.IsFloorAttackAdjacent(6, 5, 4, 5), Is.False);
    }
}

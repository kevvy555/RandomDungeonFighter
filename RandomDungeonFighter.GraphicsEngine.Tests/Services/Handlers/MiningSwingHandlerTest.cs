using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Handlers;

[TestFixture]
public sealed class MiningSwingHandlerTest
{
    [TestCase(10.5f, 9.0f, VoxelErosionSide.North)]
    [TestCase(11.2f, 9.8f, VoxelErosionSide.NorthEast)]
    [TestCase(12.0f, 10.5f, VoxelErosionSide.East)]
    [TestCase(11.2f, 11.2f, VoxelErosionSide.SouthEast)]
    [TestCase(10.5f, 12.0f, VoxelErosionSide.South)]
    [TestCase(9.8f, 11.2f, VoxelErosionSide.SouthWest)]
    [TestCase(9.0f, 10.5f, VoxelErosionSide.West)]
    [TestCase(9.8f, 9.8f, VoxelErosionSide.NorthWest)]
    public void ResolveErosionSide_UsesEightOctants(float playerAbsX, float playerAbsY, VoxelErosionSide expected)
    {
        var side = MiningSwingHandler.ResolveErosionSide(playerAbsX, playerAbsY, voxelAbsX: 10, voxelAbsY: 10);
        Assert.That(side, Is.EqualTo(expected));
    }

    [Test]
    public void ResolveErosionSide_UsesCardinalAtNearAxisBoundary()
    {
        var side = MiningSwingHandler.ResolveErosionSide(
            playerAbsX: 11.5f,
            playerAbsY: 10.9f,
            voxelAbsX: 10,
            voxelAbsY: 10);

        Assert.That(side, Is.EqualTo(VoxelErosionSide.East));
    }

    [Test]
    public void ResolveErosionSide_UsesDiagonalBeyondAxisBoundary()
    {
        var side = MiningSwingHandler.ResolveErosionSide(
            playerAbsX: 11.5f,
            playerAbsY: 11.2f,
            voxelAbsX: 10,
            voxelAbsY: 10);

        Assert.That(side, Is.EqualTo(VoxelErosionSide.SouthEast));
    }

    [TestCase(12.0f, 10.5f, VoxelErosionSide.East)]
    [TestCase(11.2f, 11.2f, VoxelErosionSide.SouthEast)]
    [TestCase(10.5f, 12.0f, VoxelErosionSide.South)]
    [TestCase(9.8f, 11.2f, VoxelErosionSide.SouthWest)]
    [TestCase(9.0f, 10.5f, VoxelErosionSide.West)]
    [TestCase(9.8f, 9.8f, VoxelErosionSide.NorthWest)]
    [TestCase(10.5f, 9.0f, VoxelErosionSide.North)]
    [TestCase(11.2f, 9.8f, VoxelErosionSide.NorthEast)]
    public void ComputeChunkSpawnPosition_AnchorsInsideMatchingEdgeBand(
        float playerAbsX,
        float playerAbsY,
        VoxelErosionSide expectedSide)
    {
        var rng = new System.Random(12345);
        var point = MiningSwingHandler.ComputeChunkSpawnPosition(
            rng,
            playerAbsX,
            playerAbsY,
            voxelAbsX: 10,
            voxelAbsY: 10);

        var resolved = MiningSwingHandler.ResolveErosionSide(playerAbsX, playerAbsY, 10, 10);
        Assert.That(resolved, Is.EqualTo(expectedSide));
        Assert.That(IsInEdgeBand(point, 10, 10, expectedSide, 0.18f), Is.True);
    }

    private static bool IsInEdgeBand(Vector2 p, long tileX, long tileY, VoxelErosionSide side, float bandDepth)
    {
        var minX = tileX;
        var maxX = tileX + 1f;
        var minY = tileY;
        var maxY = tileY + 1f;
        var eastMinX = maxX - bandDepth;
        var westMaxX = minX + bandDepth;
        var southMinY = maxY - bandDepth;
        var northMaxY = minY + bandDepth;

        if (p.X < minX || p.X > maxX || p.Y < minY || p.Y > maxY)
            return false;

        return side switch
        {
            VoxelErosionSide.North => p.Y <= northMaxY,
            VoxelErosionSide.NorthEast => p.X >= eastMinX && p.Y <= northMaxY,
            VoxelErosionSide.East => p.X >= eastMinX,
            VoxelErosionSide.SouthEast => p.X >= eastMinX && p.Y >= southMinY,
            VoxelErosionSide.South => p.Y >= southMinY,
            VoxelErosionSide.SouthWest => p.X <= westMaxX && p.Y >= southMinY,
            VoxelErosionSide.West => p.X <= westMaxX,
            VoxelErosionSide.NorthWest => p.X <= westMaxX && p.Y <= northMaxY,
            _ => false
        };
    }
}

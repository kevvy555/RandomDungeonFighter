using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Handlers;

[TestFixture]
public sealed class MiningSwingHandlerTest
{
    [Test]
    public void ResolveErosionSide_PicksEastWest_WhenHorizontalDeltaDominates()
    {
        var east = MiningSwingHandler.ResolveErosionSide(playerAbsX: 12f, playerAbsY: 8f, voxelAbsX: 10, voxelAbsY: 8);
        var west = MiningSwingHandler.ResolveErosionSide(playerAbsX: 8f, playerAbsY: 8f, voxelAbsX: 10, voxelAbsY: 8);

        Assert.That(east, Is.EqualTo(VoxelErosionSide.East));
        Assert.That(west, Is.EqualTo(VoxelErosionSide.West));
    }

    [Test]
    public void ResolveErosionSide_PicksNorthSouth_WhenVerticalDeltaDominates()
    {
        var south = MiningSwingHandler.ResolveErosionSide(playerAbsX: 10f, playerAbsY: 12f, voxelAbsX: 10, voxelAbsY: 8);
        var north = MiningSwingHandler.ResolveErosionSide(playerAbsX: 10f, playerAbsY: 4f, voxelAbsX: 10, voxelAbsY: 8);

        Assert.That(south, Is.EqualTo(VoxelErosionSide.South));
        Assert.That(north, Is.EqualTo(VoxelErosionSide.North));
    }
}

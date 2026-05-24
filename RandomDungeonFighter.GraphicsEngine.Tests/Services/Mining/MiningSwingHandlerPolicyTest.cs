using Microsoft.Xna.Framework;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Combat.Swing;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.GraphicsEngine.Services.Mining;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Mining;

[TestFixture]
public sealed class MiningSwingHandlerPolicyTest
{
    [TestCase(10.0f, 9.0f, VoxelErosionSide.North)]
    [TestCase(12.0f, 10.5f, VoxelErosionSide.East)]
    [TestCase(10.5f, 10.5f, VoxelErosionSide.South)]
    public void ResolveErosionSide_UsesEightOctants(float playerAbsX, float playerAbsY, VoxelErosionSide expected)
    {
        var side = MiningSwingHandlerPolicy.ResolveErosionSide(playerAbsX, playerAbsY, voxelAbsX: 10, voxelAbsY: 10);
        Assert.That(side, Is.EqualTo(expected));
    }

    [TestCase(PlayerSwingKind.MiningAngled, AttackId.MiningAngled)]
    [TestCase(PlayerSwingKind.MiningOverhead, AttackId.MiningOverhead)]
    public void ResolveMiningAttackId_UsesSelectedSwingKind(PlayerSwingKind selected, AttackId expected) =>
        Assert.That(MiningSwingHandlerPolicy.ResolveMiningAttackId(selected), Is.EqualTo(expected));

    [Test]
    public void ComputeChunkScatterPosition_PlacesOnWalkableFloorWithinRadius()
    {
        var digState = new CelestialBodyState();
        const long absZ = 5;
        for (var y = 8; y <= 12; y++)
        for (var x = 8; x <= 12; x++)
            digState.SetDug(x, y, absZ);

        var point = MiningSwingHandlerPolicy.ComputeChunkScatterPosition(
            new Random(12345), 10.5f, 10.5f, absZ, digState);

        var tileX = (long)Math.Floor(point.X);
        var tileY = (long)Math.Floor(point.Y);
        Assert.That(MiningSwingHandlerPolicy.IsWalkableFloorTile(digState, tileX, tileY, absZ), Is.True);
        var dx = point.X - 10.5f;
        var dy = point.Y - 10.5f;
        Assert.That(dx * dx + dy * dy, Is.LessThanOrEqualTo(MiningSwingHandlerPolicy.ChunkScatterMaxRadiusTiles * MiningSwingHandlerPolicy.ChunkScatterMaxRadiusTiles + 1e-4f));
    }
}

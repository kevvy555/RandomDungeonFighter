using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class VoxelTypeClassifierTest
{
    [Test]
    public void ClassifierPreservesLegacyStructurePrecedence()
    {
        var body = new CelestialBodyState();
        Assert.That(VoxelTypeClassifier.Classify(body, 2, 3, 4), Is.EqualTo(VoxelTileType.Rock));
        body.SetDug(2, 3, 4);
        Assert.That(VoxelTypeClassifier.Classify(body, 2, 3, 4), Is.EqualTo(VoxelTileType.Floor));
        body.SetRoom(2, 3, 4);
        Assert.That(VoxelTypeClassifier.Classify(body, 2, 3, 4), Is.EqualTo(VoxelTileType.Room));
        body.SetCorridor(2, 3, 4);
        Assert.That(VoxelTypeClassifier.Classify(body, 2, 3, 4), Is.EqualTo(VoxelTileType.Corridor));
        body.SetStairs(2, 3, 4);
        Assert.That(VoxelTypeClassifier.Classify(body, 2, 3, 4), Is.EqualTo(VoxelTileType.Stairs));
    }
}

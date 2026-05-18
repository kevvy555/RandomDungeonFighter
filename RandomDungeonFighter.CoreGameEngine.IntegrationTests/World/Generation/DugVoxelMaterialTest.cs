using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.World.Generation;

[TestFixture]
public sealed class DugVoxelMaterialTest
{
    [Test]
    public void DugVoxel_RetainsMaterialIdForExcavatedRockRendering()
    {
        var body = new CelestialBodyState();
        var materialId = new DefinitionId("iron_ore");
        const long x = 12, y = 34, z = 5;

        body.SetMaterialId(x, y, z, materialId);
        body.SetDug(x, y, z);

        Assert.That(body.IsDug(x, y, z), Is.True);
        Assert.That(body.GetMaterialId(x, y, z), Is.EqualTo(materialId));
    }
}

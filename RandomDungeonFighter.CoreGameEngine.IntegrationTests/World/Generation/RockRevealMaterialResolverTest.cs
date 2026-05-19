using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.World.Generation;

[TestFixture]
public sealed class RockRevealMaterialResolverTest
{
    [Test]
    public void Resolve_UsesUndugVoxelOneStepBelowOnAbsZ()
    {
        var body = new CelestialBodyState();
        var sphere = new SphereRegionShape(0, 0, 0, radius: 50);
        const int segSize = 32;
        var surfaceMat = new DefinitionId("mat_sandstone");
        var deeperMat = new DefinitionId("mat_granite");

        const long x = 64, y = 64, z = 20;
        body.SetMaterialId(x, y, z, surfaceMat);
        body.SetMaterialId(x, y, z + 1, deeperMat);

        var revealed = RockRevealMaterialResolver.Resolve(body, sphere, segSize, x, y, z);

        Assert.That(revealed, Is.EqualTo(deeperMat));
    }

    [Test]
    public void Resolve_FallsBackToCurrentVoxelWhenBelowIsDug()
    {
        var body = new CelestialBodyState();
        var sphere = new SphereRegionShape(0, 0, 0, radius: 50);
        const int segSize = 32;
        var surfaceMat = new DefinitionId("mat_basalt");

        const long x = 80, y = 80, z = 10;
        body.SetMaterialId(x, y, z, surfaceMat);
        body.SetDug(x, y, z + 1);

        var revealed = RockRevealMaterialResolver.Resolve(body, sphere, segSize, x, y, z);

        Assert.That(revealed, Is.EqualTo(surfaceMat));
    }
}

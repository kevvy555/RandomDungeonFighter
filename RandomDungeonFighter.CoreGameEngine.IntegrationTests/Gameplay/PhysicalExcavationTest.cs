using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalExcavationTest
{
    [Test]
    public void PartialHitsYieldExactlyOneVoxelVolumeAndOnlyBreakOnce()
    {
        var body=new CelestialBodyState();
        var sphere=new SphereRegionShape(0,0,0,4);
        var target=VoxelAddress.FromAbsolute(-1,0,0,8);
        var material=new DefinitionId("mat_iron");
        body.SetMaterialId(-1,0,0,material);
        var world=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,sphere,body));
        var mining=new PhysicalExcavation(world);
        var first=mining.Hit(body,sphere,target,3,10);
        Assert.That(first.VoxelBroken,Is.False);
        Assert.That(first.MaterialId,Is.EqualTo(material));
        Assert.That(world.IsSolid(target),Is.True);
        // A new controller/volume-query lifetime must not reset already mined HP.
        mining=new PhysicalExcavation(world);
        Assert.That(mining.RemainingFraction(body,target),Is.EqualTo(.7).Within(1e-12));
        var last=mining.Hit(body,sphere,target,100,10);
        Assert.That(last.VoxelBroken,Is.True);
        Assert.That(world.IsSolid(target),Is.False);
        Assert.That(body.Geometry.PartialDamage,Is.Empty);
        Assert.That(first.RemovedVolume+last.RemovedVolume,Is.EqualTo(Math.Pow(1d/8,3)).Within(1e-12));
        Assert.That(mining.Hit(body,sphere,target,100,10).Success,Is.False);
    }
}

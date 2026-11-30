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

    [Test]
    public void PartialDamageSurvivesSplitSaveAndCannotYieldRemovedVolumeAgain()
    {
        var config=new SessionConfig(8,123,3,RoomCount:1,MinRoomCount:1,
            MinRoomSize:3,MaxRoomSize:3,MinDungeonLevels:1,MaxDungeonLevels:1);
        var session=GameSession.CreateOnCelestialBody(EntityId.New(),config,1,1);
        var (bodyId,body)=session.SphereDigStates.First();
        var sphere=session.Spatial!.FindAllSphereRegions().Single(p=>p.Region.Id==bodyId).Sphere;
        var world=new WorldVolumeQueries(8,session.CreateVolume);
        var target=Enumerable.Range(-7,15).Select(i=>VoxelAddress.FromAbsolute(
            (long)(sphere.CenterX*8)+i,(long)(sphere.CenterY*8),(long)(sphere.CenterZ*8),8))
            .First(cell=>sphere.ContainsVoxel(cell.Segment,8,cell.X,cell.Y,cell.Z)&&world.IsSolid(cell));
        var (x,y,z)=target.ToAbsolute(8);
        body.SetMaterialId(x,y,z,new DefinitionId("mat_iron"));
        var first=new PhysicalExcavation(world).Hit(body,sphere,target,4,10);
        var persisted=System.Text.Json.JsonSerializer.Deserialize<RandomDungeonFighter.CoreGameEngine.Models.WorldSaveDocument>(
            System.Text.Json.JsonSerializer.Serialize(SaveGameSerializer.ToWorldDocument(session)))!;
        var restored=SaveGameSerializer.FromDocuments(SaveGameSerializer.ToSessionDocument(session),persisted);
        var restoredBody=restored.SphereDigStates[bodyId];
        var restoredWorld=new WorldVolumeQueries(8,restored.CreateVolume);
        var mining=new PhysicalExcavation(restoredWorld);
        Assert.That(mining.RemainingFraction(restoredBody,target),Is.EqualTo(.6).Within(1e-12));
        var last=mining.Hit(restoredBody,sphere,target,100,20);
        Assert.That(last.VoxelBroken,Is.True);
        Assert.That(first.RemovedVolume+last.RemovedVolume,Is.EqualTo(Math.Pow(1d/8,3)).Within(1e-12));
        Assert.That(mining.Hit(restoredBody,sphere,target,100,20).Success,Is.False);
    }

    [Test]
    public void UnrepresentablySmallImpactDoesNotProducePhantomMaterial()
    {
        var body=new CelestialBodyState();
        var sphere=new SphereRegionShape(0,0,0,2);
        var target=VoxelAddress.FromAbsolute(0,0,0,8);
        var world=new WorldVolumeQueries(8,a=>new CelestialSegmentVolume(a,8,sphere,body));
        var result=new PhysicalExcavation(world).Hit(body,sphere,target,double.Epsilon,100);
        Assert.That(result.Success,Is.False);
        Assert.That(body.Geometry.PartialDamage,Is.Empty);
    }

    [Test]
    public void GeometryCarveClearsPartialDamageAndCannotRestoreItOnOpenCell()
    {
        var geometry=new VoxelGeometryState();
        geometry.SetPartialDamage(-8,0,7,new VoxelDamageState(4,10));
        geometry.SetDug(-8,0,7);
        Assert.That(geometry.PartialDamage,Is.Empty);
        Assert.Throws<ArgumentException>(()=>geometry.SetPartialDamage(-8,0,7,new VoxelDamageState(4,10)));
    }
}

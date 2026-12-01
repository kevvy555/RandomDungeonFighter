using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalSurfaceEntranceMotionTest
{
    [TestCase(false)]
    [TestCase(true)]
    public void CandidateAnatomicalMouthDescentChecksWholeRotationBeforeEntering(bool blocked)
    {
        const int size=8;
        var sphere=new SphereRegionShape(0,0,0,2);
        var body=new CelestialBodyState();body.SetShaft(15,0,0);
        var world=new WorldVolumeQueries(size,a=>new CelestialSegmentVolume(a,size,sphere,body));
        var solver=new TerrainMotionSolver(world,isEnvelopeBlocked:(p,half)=>
            blocked&&world.GetKind(VoxelAddress.FromPosition(p,size))==SegmentTileKind.Open&&half.Z>.4f);
        var entrance=new PhysicalSurfaceEntranceMotion(world,solver);
        var start=VoxelAddress.FromAbsolute(16,0,0,size).Center;
        var target=VoxelAddress.FromAbsolute(15,0,0,size).Center;
        var shape=new PhysicalClearanceShape(new AnatomicalCollisionEnvelope(.15f,.45f),Vector3.UnitX);
        Assert.That(entrance.FindMouth(VoxelAddress.FromPosition(start,size),Vector3.UnitX),Is.EqualTo(VoxelAddress.FromPosition(target,size)));
        Assert.That(entrance.TryDescend(start,Vector3.UnitX,1,shape,out var reached),Is.True);
        Assert.That(reached,Is.EqualTo(blocked?start:target));
        if(!blocked)
            Assert.That(solver.CanOccupy(reached,shape.Anatomy!.Value,Vector3.UnitZ),Is.True);
    }
}

using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class TerrainMotionSolverTest
{
    [Test]
    public void SweptMotionCannotTunnelThroughSolidNeighborAndSlidesAlongFace()
    {
        var queries=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            a.SegX>=1?SegmentTileKind.Rock:SegmentTileKind.Space));
        var solver=new TerrainMotionSolver(queries);
        var start=new SpatialCoordinate(0,0,0,7,2,2);
        var result=solver.Sweep(start,new Vector3(3,2,0),.25f);
        Assert.That(result.Segment.SegX,Is.Zero);
        Assert.That(result.Local.X,Is.LessThanOrEqualTo(7.75f));
        Assert.That(result.Local.Y,Is.EqualTo(4).Within(.001));
        Assert.That(solver.CanOccupy(result,.25f),Is.True);
    }

    [Test]
    public void ClearMovementCrossesAllSegmentAxes()
    {
        var queries=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,SegmentTileKind.Space));
        var solver=new TerrainMotionSolver(queries);
        var start=new SpatialCoordinate(0,0,0,7.5f,.5f,7.5f);
        var next=solver.Sweep(start,new Vector3(1,-1,1),.25f);
        Assert.That(next.Segment,Is.EqualTo(new SegmentAddress(1,-1,1)));
        var delta=SpatialCoordinateMath.RelativeTo(next,start,8);
        Assert.That(delta.X,Is.EqualTo(1).Within(.001));
        Assert.That(delta.Y,Is.EqualTo(-1).Within(.001));
        Assert.That(delta.Z,Is.EqualTo(1).Within(.001));
    }

    [Test]
    public void ClearEndpointOrientationsDoNotPermitAnObstructedIntermediateRotation()
    {
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            a.SegX<0?SegmentTileKind.Rock:SegmentTileKind.Space));
        var solver=new TerrainMotionSolver(world);
        var shape=new AnatomicalCollisionEnvelope(.15f,.45f);
        var from=Vector3.Normalize(new Vector3(1,0,1));
        var to=Vector3.Normalize(new Vector3(1,0,-1));
        var start=new SpatialCoordinate(0,0,0,.4f,2,2);
        Assert.That(solver.CanOccupy(start,shape,from),Is.True);
        Assert.That(solver.CanOccupy(start,shape,to),Is.True);
        Assert.That(solver.CanReorient(start,shape,from,to),Is.False);
        Assert.That(solver.TrySweepReoriented(start,start,shape,from,to,out var reached),Is.False);
        Assert.That(reached,Is.EqualTo(start));
    }

    [Test]
    public void ReorientedSweepCrossesSegmentBoundaryOnlyWhenDynamicEnvelopeIsClear()
    {
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,SegmentTileKind.Open));
        var blocked=true;var queries=0;
        var solver=new TerrainMotionSolver(world,isEnvelopeBlocked:(p,half)=>
        {queries++;return blocked&&p.Segment.SegX==1&&half.Z>.4f;});
        var envelope=new AnatomicalCollisionEnvelope(.15f,.45f);
        var start=new SpatialCoordinate(0,0,0,7.5f,2,2);
        var target=new SpatialCoordinate(1,0,0,.5f,2,2);
        Assert.That(solver.TrySweepReoriented(start,target,envelope,Vector3.UnitX,Vector3.UnitZ,out var reached),Is.False);
        Assert.That(reached,Is.EqualTo(start));
        Assert.That(queries,Is.GreaterThan(0));
        blocked=false;
        Assert.That(solver.TrySweepReoriented(start,target,envelope,Vector3.UnitX,Vector3.UnitZ,out reached),Is.True);
        Assert.That(reached,Is.EqualTo(target));
        Assert.Throws<InvalidOperationException>(()=>new TerrainMotionSolver(world,(p,r)=>false)
            .CanReorient(start,envelope,Vector3.UnitX,Vector3.UnitZ));
    }
}

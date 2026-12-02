using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class GroundGravityTest
{
    [Test]
    public void FallingUsesTerrainContactAcrossSegmentBoundaryAndSettles()
    {
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            a.SegZ<0?SegmentTileKind.Rock:SegmentTileKind.Space));
        var solver=new TerrainMotionSolver(world);
        var gravity=new GroundGravity();
        var position=new SpatialCoordinate(0,0,0,2,2,2);
        for(var i=0;i<60;i++)position=gravity.Step(solver,position,.35f,Vector3.UnitZ,1f/60);
        Assert.That(position.Segment.SegZ,Is.Zero);
        Assert.That(position.Local.Z,Is.EqualTo(.35f).Within(.026));
        Assert.That(GroundGravity.HasSupport(solver,position,.35f,Vector3.UnitZ),Is.True);
        Assert.That(gravity.Step(solver,position,.35f,Vector3.UnitZ,.1f),Is.EqualTo(position));
    }

    [Test]
    public void SupportProbeDoesNotLeaveActorFloatingAboveActualContact()
    {
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            a.SegZ<0?SegmentTileKind.Rock:SegmentTileKind.Space));
        var solver=new TerrainMotionSolver(world);
        var gravity=new GroundGravity();
        var position=new SpatialCoordinate(0,0,0,2,2,.374f);
        Assert.That(GroundGravity.HasSupport(solver,position,.35f,Vector3.UnitZ),Is.True);
        for(var i=0;i<60;i++)position=gravity.Step(solver,position,.35f,Vector3.UnitZ,1f/60);
        Assert.That(position.Local.Z,Is.EqualTo(.35f).Within(.001));
        Assert.That(solver.CanOccupy(position,.35f),Is.True);
    }

    [Test]
    public void TerminalVelocityIntegrationIsIndependentOfFramePartition()
    {
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            a.SegZ<0?SegmentTileKind.Rock:SegmentTileKind.Space));
        var solver=new TerrainMotionSolver(world);
        var start=new SpatialCoordinate(0,0,0,2,2,6.5f);
        var coarse=new GroundGravity();
        var fine=new GroundGravity();
        var once=coarse.Step(solver,start,.35f,Vector3.UnitZ,1);
        var many=start;
        for(var i=0;i<60;i++)many=fine.Step(solver,many,.35f,Vector3.UnitZ,1f/60);
        Assert.That(once.Local.Z,Is.EqualTo(1.25f).Within(.001));
        Assert.That(many.Local.Z,Is.EqualTo(once.Local.Z).Within(.002));
        Assert.That(fine.Speed,Is.EqualTo(GroundGravity.TerminalFallSpeed));
    }

    [Test]
    public void JumpUsesSameGravityForAscentApexAndLanding()
    {
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            a.SegZ<0?SegmentTileKind.Rock:SegmentTileKind.Space));
        var solver=new TerrainMotionSolver(world);
        var start=new SpatialCoordinate(0,0,0,2,2,.3501f);
        var gravity=new GroundGravity();
        gravity.LaunchJump();
        var apex=gravity.Step(solver,start,.35f,Vector3.UnitZ,GroundGravity.NominalJumpDuration/2);
        Assert.That(apex.Local.Z-start.Local.Z,Is.EqualTo(GroundGravity.NominalJumpHeight).Within(.002));
        Assert.That(gravity.UpwardSpeed,Is.EqualTo(0).Within(.0001));
        var position=gravity.Step(solver,apex,.35f,Vector3.UnitZ,GroundGravity.NominalJumpDuration/2);
        for(var i=0;i<30;i++)position=gravity.Step(solver,position,.35f,Vector3.UnitZ,1f/60);
        Assert.That(position.Local.Z,Is.EqualTo(.35f).Within(.001));
        Assert.That(gravity.Speed,Is.Zero);
    }

    [Test]
    public void CeilingCollisionCancelsAscentAndUsesRemainingTimeToFall()
    {
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            a.SegZ!=0?SegmentTileKind.Rock:SegmentTileKind.Space));
        var solver=new TerrainMotionSolver(world);
        var gravity=new GroundGravity();
        var start=new SpatialCoordinate(0,0,0,2,2,7.6f);
        gravity.LaunchJump();
        var result=gravity.Step(solver,start,.35f,Vector3.UnitZ,.15f);
        Assert.That(result.Local.Z,Is.LessThan(start.Local.Z));
        Assert.That(gravity.UpwardSpeed,Is.Zero);
        Assert.That(gravity.Speed,Is.GreaterThan(0));
        Assert.That(solver.CanOccupy(result,.35f),Is.True);
    }

    [Test]
    public void SurfaceSupportUsesSuppliedRadialUpRatherThanGlobalZ()
    {
        var world=new WorldVolumeQueries(8,a=>new UniformSegmentVolume(a,8,
            a.SegX<0?SegmentTileKind.Rock:SegmentTileKind.Space));
        var solver=new TerrainMotionSolver(world);
        var gravity=new GroundGravity();
        var position=new SpatialCoordinate(0,0,0,2,2,2);
        for(var i=0;i<60;i++)position=gravity.Step(solver,position,.35f,Vector3.UnitX,1f/60);
        Assert.That(position.Local.X,Is.EqualTo(.35f).Within(.026));
        Assert.That(position.Local.Z,Is.EqualTo(2));
    }
}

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

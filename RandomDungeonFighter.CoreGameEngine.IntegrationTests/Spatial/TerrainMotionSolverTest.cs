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
}

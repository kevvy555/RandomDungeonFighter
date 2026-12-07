using NUnit.Framework;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine.Terrain;

public sealed class MiningBrushTest
{
    [TestCase(1d,4d)]
    [TestCase(10d,1.5d)]
    [TestCase(100d,4d)]
    public void DepthAndWidthAreIndependentAndEndAtRequestedDistance(double depth,double radius)
    {
        var hit=MetricPosition.FromMetres("p",new(1000,1000,1000));
        var direction=new Vector3D(1,-2,1).Normalize();
        var brush=MiningBrush.Create(Guid.NewGuid(),hit,direction,depth,radius);
        Assert.DoesNotThrow(brush.Validate);
        Assert.That(brush.Distance(hit.Translate(direction*(depth-.01))),Is.LessThan(0));
        Assert.That(brush.Distance(hit.Translate(direction*(depth+.01))),Is.GreaterThan(0));
        var middle=hit.Translate(direction*(depth*.5));
        var transverse=brush.Basis!.X;
        Assert.That(brush.Distance(middle.Translate(transverse*(radius+.01))),Is.GreaterThan(0));
    }

    [Test]
    public void LongDiagonalShaftIndexesOnlyConservativeNearbyCubes()
    {
        var hit=MetricPosition.FromMetres("p",new(1000,1000,1000));
        var direction=new Vector3D(1,1,1).Normalize();
        var brush=MiningBrush.Create(Guid.NewGuid(),hit,direction,100,4);
        var keys=BodyVolumeChunk.Affected(brush).ToHashSet();
        Assert.That(keys.Count,Is.LessThan(256));
        for(int i=0;i<=100;i++)
            Assert.That(keys.Contains(BodyVolumeChunk.At(hit.Translate(direction*i))),Is.True);
    }

    [TestCase(0d)]
    [TestCase(101d)]
    public void OutOfRangeDepthIsRejected(double depth)
    {
        var hit=MetricPosition.FromMetres("p",new(1000,1000,1000));
        Assert.Throws<ArgumentOutOfRangeException>(()=>MiningBrush.Create(Guid.NewGuid(),hit,new(1,0,0),depth,1));
    }
}

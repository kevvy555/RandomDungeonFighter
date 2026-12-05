using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using WorldEngine.Spatial;
using NUnit.Framework;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class MetricPositionTest
{
    [Test]
    public void NormalizesAllAxes()
    {
        var p=new MetricPosition("planet",2,-2,3,new(1024,-.25,2050));
        Assert.That((p.SegmentX,p.SegmentY,p.SegmentZ),Is.EqualTo((3L,-3L,5L)));
        Assert.That(p.Offset,Is.EqualTo(new Vector3D(0,1023.75,2)));
    }

    [Test]
    public void NearbyDifferencesRetainPrecisionAtLargeIndices()
    {
        var p=new MetricPosition("planet",long.MaxValue-3,long.MinValue+3,0,new(1023.5,1,0));
        var q=p.Translate(new(.75,-2,.001));
        Assert.That(q.RelativeTo(p),Is.EqualTo(new Vector3D(.75,-2,.001)));
    }

    [Test]
    public void RejectsOverflowAndOtherFrames()
    {
        Assert.Throws<OverflowException>(()=>new MetricPosition("p",long.MaxValue,0,0,new(1024,0,0)));
        Assert.Throws<ArgumentException>(()=>MetricPosition.Origin("p").RelativeTo(MetricPosition.Origin("q")));
    }

    [Test]
    public void PlanetSurfaceRoundTripAndLocalOrigin()
    {
        var address=new CubeSphereSurfaceAddress(CubeSphereFaceId.PositiveZ,.2,-.3,-25);
        var p=PlanetCoordinates.FromSurface("p",6371000,address);
        var result=PlanetCoordinates.ToSurface(p,6371000);
        Assert.That(result.FaceId,Is.EqualTo(address.FaceId));
        Assert.That(result.U,Is.EqualTo(address.U).Within(1e-10));
        Assert.That(result.V,Is.EqualTo(address.V).Within(1e-10));
        Assert.That(result.ElevationMeters,Is.EqualTo(-25).Within(1e-7));
        var local=new LocalPlanetFrame("p",6371000,address);
        var displacement=new Vector3D(.05,2,-3);
        Assert.That((local.ToLocal(local.ToWorld(displacement))-displacement).Length(),Is.LessThan(1e-8));
    }
}

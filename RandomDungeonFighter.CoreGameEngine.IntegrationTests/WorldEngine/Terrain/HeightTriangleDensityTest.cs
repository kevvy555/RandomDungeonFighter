using NUnit.Framework;
using WorldEngine.Terrain;
using WorldEngine.Spatial;
using MineIT.WorldGeneration.Coordinates.Geometry;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine.Terrain;

public sealed class HeightTriangleDensityTest
{
    [Test]
    public void SteepOriginalSurfaceRemainsZeroAtColliderAndSolidBelow()
    {
        var density=new HeightTriangleDensity();
        density.Add(new(0,0,0),new(64,128,0),new(0,0,64));
        Assert.That(density.TrySample(new(32,64,12),out double on),Is.True);
        Assert.That(on,Is.EqualTo(0).Within(1e-9));
        Assert.That(density.TrySample(new(32,63,12),out double below),Is.True);
        Assert.That(below,Is.EqualTo(-1).Within(1e-9));
        Assert.That(density.TrySample(new(32,65,12),out double above),Is.True);
        Assert.That(above,Is.EqualTo(1).Within(1e-9));
        Assert.That(density.TrySample(new(80,0,80),out _),Is.False);
    }
    [Test]
    public void FineCliffExcavationRemovesBrushNotEntireChunk()
    {
        var density=new HeightTriangleDensity();
        density.Add(new(-16,-32,-16),new(32,64,-16),new(-16,-32,32));
        density.Add(new(32,64,32),new(-16,-32,32),new(32,64,-16));
        var key=new BodyVolumeChunk("p",0,0,0);
        var edits=new TerrainEdits("p");
        var centre=MetricPosition.FromMetres("p",new(4,8,8));
        edits.Commit(new(Guid.NewGuid(),EditKind.Remove,BrushKind.Sphere,centre,new(1.5,1.5,1.5)));
        double Field(MetricPosition p)
        {
            if(!density.TrySample(p.ToMetres(),out double value))throw new InvalidOperationException("Missing height");
            return value;
        }
        var mesh=MarchingCubes.BuildBodyChunk(key,new BodyVolumeEditIndex("p",edits.Snapshot()),Field,spacing:.5);
        var carved=DensityMeshRaycast.Cast(mesh,new(4,14,8),new(0,-1,0),14);
        var untouched=DensityMeshRaycast.Cast(mesh,new(2,14,8),new(0,-1,0),14);
        Assert.That(carved.HasValue,Is.True);
        Assert.That(carved!.Value.Position.Y,Is.LessThan(7));
        Assert.That(untouched.HasValue,Is.True);
        Assert.That(untouched!.Value.Position.Y,Is.EqualTo(4).Within(.01));
    }
}

using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class SplineAnatomyTest
{
    [Test]
    public void CurvedPathRetainsContinuousFramesAndExactUvSeams()
    {
        var path=Enumerable.Range(0,32).Select(i=>
        {
            var t=i*.07f;
            return new SplineCrossSection(new(MathF.Sin(t),0,1-MathF.Cos(t)),.08f,.06f);
        }).ToArray();
        var a=SplineAnatomy.Build(path,16);
        Assert.That(a.Mesh.Vertices.Count,Is.EqualTo(32*17+2));
        for(var i=1;i<a.Rings.Count;i++)
            Assert.That(Vector3.Dot(a.Rings[i-1].Width,a.Rings[i].Width),Is.GreaterThan(0));
        for(var i=0;i<path.Length;i++)
        {
            var duplicate=path.Length*16+2+i;
            Assert.That(a.Mesh.Vertices[duplicate],Is.EqualTo(a.Mesh.Vertices[i*16]));
            Assert.That(a.Mesh.Uvs[duplicate].X,Is.EqualTo(1));
            Assert.That(a.Longitudinal[duplicate],Is.EqualTo(a.Longitudinal[i*16]));
        }
    }

    [Test]
    public void CoincidentSamplesAreRejected()
    {
        var p=new SplineCrossSection(Vector3.Zero,.1f,.1f);
        Assert.Throws<ArgumentException>(()=>SplineAnatomy.Build([p,p],16));
    }
}

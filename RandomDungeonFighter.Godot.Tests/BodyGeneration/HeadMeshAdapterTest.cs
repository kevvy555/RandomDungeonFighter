using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

namespace RandomDungeonFighter.Godot.Tests.BodyGeneration;

public sealed class HeadMeshAdapterTest
{
    [TestCase(0f,0f)]
    [TestCase(1f,1f)]
    [TestCase(.34f,.83f)]
    public void NativeCornerWeightsHaveExactPositionParity(float nose,float eyes)
    {
        var m=new HeadMorphModel(OvalHeadGenerator.Create(),HeadLandmarks.Default);
        var p=new HeadParameters(.5f,nose,eyes);
        var w=HeadMeshAdapter.NativeWeights(p);
        Assert.That(w.All(v=>v>=0),Is.True);
        Assert.That(w.Sum(),Is.LessThanOrEqualTo(1.000001f));
        var a=m.Blend(new(.5f,1,0));var b=m.Blend(new(.5f,0,1));var c=m.Blend(new(.5f,1,1));
        var native=Enumerable.Range(0,a.Length).Select(i=>m.Basis.Vertices[i]*(1-w.Sum())+a[i]*w[0]+b[i]*w[1]+c[i]*w[2]).ToArray();
        Assert.That(native.Zip(m.Direct(p)).Max(v=>Vector3.Distance(v.First,v.Second)),Is.LessThan(.00001f));
    }
}

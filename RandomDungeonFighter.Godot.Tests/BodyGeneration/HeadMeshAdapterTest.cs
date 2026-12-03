using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

namespace RandomDungeonFighter.Godot.Tests.BodyGeneration;

public sealed class HeadMeshAdapterTest
{
    [TestCase(0f,0f,0f,0f,0f)]
    [TestCase(1f,1f,1f,1f,1f)]
    [TestCase(.34f,.83f,.25f,.96f,.61f)]
    public void NativeIndependentTargetsHaveExactPositionParity(float nose,float eyes,float mouth,float ears,float chin)
    {
        var m=new HeadMorphModel(OvalHeadGenerator.Create(),HeadLandmarks.Default);
        var p=new HeadParameters(.5f,nose,eyes,mouth,ears,chin);
        var w=HeadMeshAdapter.NativeWeights(p);
        Assert.That(w,Is.EqualTo(new[]{nose,eyes,mouth,ears,chin}));
        var targets=m.Targets.Select(t=>MorphTarget.Blend(m.Basis,[(t,1f)])).ToArray();
        var result=m.Basis.Vertices.ToArray();
        for(var j=0;j<w.Length;j++)
        for(var i=0;i<result.Length;i++)
            result[i]+=(targets[j][i]-m.Basis.Vertices[i])*w[j];
        Assert.That(result.Zip(m.Direct(p)).Max(v=>Vector3.Distance(v.First,v.Second)),Is.LessThan(.00001f));
    }
}

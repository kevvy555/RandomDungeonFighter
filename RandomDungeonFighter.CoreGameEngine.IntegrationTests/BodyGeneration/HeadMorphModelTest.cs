using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class HeadMorphModelTest
{
    [Test]
    public void OvalIsClosedAndHasFiniteOutwardNormals()
    {
        var mesh=OvalHeadGenerator.Create();
        var edges=new Dictionary<(int,int),int>();
        for(var i=0;i<mesh.Indices.Count;i+=3)
        {
            var a=mesh.Indices[i];var b=mesh.Indices[i+1];var c=mesh.Indices[i+2];
            Assert.That(Vector3.Cross(mesh.Vertices[b]-mesh.Vertices[a],mesh.Vertices[c]-mesh.Vertices[a]).LengthSquared(),Is.GreaterThan(0));
            foreach(var (x,y) in new[]{(a,b),(b,c),(c,a)})
            {
                var key=(Math.Min(x,y),Math.Max(x,y));
                edges[key]=edges.GetValueOrDefault(key)+1;
            }
        }
        Assert.That(edges.Values.All(n=>n==2),Is.True);
        var normals=mesh.Normals(mesh.Vertices);
        Assert.That(normals.Select((n,i)=>Vector3.Dot(n,mesh.Vertices[i])).All(dot=>dot>0),Is.True);
    }

    [Test]
    public void DirectAndSparseMorphAgreeAcrossSliderExtremesAndReset()
    {
        var model=new HeadMorphModel(OvalHeadGenerator.Create(),HeadLandmarks.Default);
        var neutral=model.Blend(HeadParameters.Neutral);
        foreach(var n in new[]{0f,.25f,.5f,1f})
        foreach(var e in new[]{0f,.5f,1f})
        {
            var p=new HeadParameters(1,n,e);
            var direct=model.Direct(p);var blend=model.Blend(p);
            Assert.That(direct.Zip(blend).Max(v=>Vector3.Distance(v.First,v.Second)),Is.LessThan(.00001f));
            Assert.That(model.Basis.Normals(blend).All(MorphMesh.Finite),Is.True);
        }
        Assert.That(model.Blend(HeadParameters.Neutral),Is.EqualTo(neutral));
    }

    [Test]
    public void NoseAndEyesChangeOnlyFrontAndEyeRadiusIncreasesSymmetrically()
    {
        var model=new HeadMorphModel(OvalHeadGenerator.Create(),HeadLandmarks.Default);
        var small=model.Blend(new(.5f,0,0));var large=model.Blend(new(.5f,1,1));
        Assert.That(Enumerable.Range(0,small.Length).Where(i=>model.Source.Vertices[i].Z<=0).All(i=>small[i]==large[i]),Is.True);
        Assert.That(large.Max(p=>p.Z),Is.GreaterThan(small.Max(p=>p.Z)));
        var left=model.Eye(new(.5f,0,0),-1);var right=model.Eye(new(.5f,1,1),1);
        Assert.That(right.Radius,Is.GreaterThan(left.Radius));
        Assert.That(left.Center.X,Is.EqualTo(-right.Center.X));
        Assert.That(HeadParameters.FromSeed(123),Is.EqualTo(HeadParameters.FromSeed(123)));
        Assert.That(HeadParameters.FromSeed(123),Is.Not.EqualTo(HeadParameters.FromSeed(124)));
    }

    [Test]
    public void NewFacialSlidersChangeTheirOwnGeometryAndKeepTopology()
    {
        var m=new HeadMorphModel(OvalHeadGenerator.Create(),HeadLandmarks.Default);
        var neutral=HeadParameters.Neutral;
        foreach(var (small,large) in new[]{
            (neutral with {MouthSize=0},neutral with {MouthSize=1}),
            (neutral with {EarSize=0},neutral with {EarSize=1}),
            (neutral with {ChinSize=0},neutral with {ChinSize=1})})
        {
            var a=m.Blend(small);var b=m.Blend(large);
            Assert.That(a.Length,Is.EqualTo(m.Source.Vertices.Count));
            Assert.That(a.Zip(b).Max(v=>Vector3.Distance(v.First,v.Second)),Is.GreaterThan(.03f));
            Assert.That(b.Zip(m.Direct(large)).Max(v=>Vector3.Distance(v.First,v.Second)),Is.LessThan(.00001f));
            Assert.That(m.Basis.Normals(b).All(MorphMesh.Finite),Is.True);
            Assert.That(Enumerable.Range(0,a.Length).Where(i=>m.Source.Vertices[i].Y>.65f).All(i=>a[i]==b[i]),Is.True);
        }
        var ears=m.Blend(neutral with {EarSize=1});
        Assert.That(ears.Max(p=>p.X),Is.GreaterThan(m.Blend(neutral with {EarSize=0}).Max(p=>p.X)));
        Assert.That(ears.Max(p=>p.X),Is.EqualTo(-ears.Min(p=>p.X)).Within(.0001f));
        var chin=m.Blend(neutral with {ChinSize=1});
        Assert.That(chin.Zip(m.Blend(neutral with {ChinSize=0})).Any(v=>v.First.Y<v.Second.Y-.03f),Is.True);
        for(var i=0;i<32;i++)
        {
            var p=HeadParameters.FromSeed(i);
            Assert.That(m.Blend(p).Zip(m.Direct(p)).Max(v=>Vector3.Distance(v.First,v.Second)),Is.LessThan(.00001f));
        }
        Assert.Throws<ArgumentOutOfRangeException>(()=>m.Blend(neutral with {EarSize=2}));
    }

    [Test]
    public void ImportedNeutralRetainsReferenceAndInvalidInputsFailExplicitly()
    {
        var source=OvalHeadGenerator.Create();
        var model=new HeadMorphModel(source,HeadLandmarks.Default,true);
        Assert.That(model.Blend(HeadParameters.Neutral).Zip(source.Vertices).Max(v=>Vector3.Distance(v.First,v.Second)),Is.LessThan(.00001f));
        Assert.Throws<ArgumentOutOfRangeException>(()=>model.Blend(new(float.NaN,0,0)));
        Assert.Throws<ArgumentException>(()=>new MorphMesh([Vector3.Zero,Vector3.One,Vector3.UnitX],[0,1,5]));
        Assert.Throws<ArgumentException>(()=>MorphTarget.Blend(source,[(new MorphTarget("bad",[new(source.Vertices.Count,Vector3.One)]),1f)]));
    }
}

using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class PelvisMeshGeneratorTest
{
    [Test]
    public void PelvisConnectsMorphedWaistAndHasOnlyThreeOpenBoundaries()
    {
        var torso=new TorsoMorphModel(TorsoMeshGenerator.Create(true)).Generate(
            new Dictionary<TorsoMorph,float>{{TorsoMorph.PelvisWidth,.8f}});
        var p=PelvisMeshGenerator.Create(torso,PelvisMorphParameters.Neutral);
        Assert.That(BodyBoundaryLoft.Boundary(p.Mesh,p.Waist),
            Is.EqualTo(BodyBoundaryLoft.Boundary(torso.Mesh,torso.Waist)));
        Assert.That(p.LeftHip.Count,Is.EqualTo(48));
        Assert.That(p.RightHip.Count,Is.EqualTo(48));
        Assert.That(p.LeftHip.Intersect(p.RightHip),Is.Empty);
        var edges=new Dictionary<(int,int),int>();
        static (int,int) Key(int a,int b)=>(Math.Min(a,b),Math.Max(a,b));
        for(var i=0;i<p.Mesh.Indices.Count;i+=3)
        {
            var a=p.Mesh.Indices[i];var b=p.Mesh.Indices[i+1];var c=p.Mesh.Indices[i+2];
            foreach(var (x,y) in new[]{(a,b),(b,c),(c,a)})
            {
                var k=Key(x,y);edges[k]=edges.GetValueOrDefault(k)+1;
            }
        }
        var expected=new HashSet<(int,int)>();
        foreach(var loop in new[]{p.Waist,p.LeftHip,p.RightHip})
            for(var i=0;i<loop.Count;i++)expected.Add(Key(loop[i],loop[(i+1)%loop.Count]));
        Assert.That(edges.Values.All(n=>n is 1 or 2),Is.True);
        Assert.That(edges.Where(x=>x.Value==1).Select(x=>x.Key),Is.EquivalentTo(expected));
        Assert.That(p.Mesh.Normals(p.Mesh.Vertices).All(MorphMesh.Finite),Is.True);
    }

    [Test]
    public void PelvisMorphsKeepTopologyAndMoveHipPivots()
    {
        var torso=TorsoMeshGenerator.Create(true);
        var a=PelvisMeshGenerator.Create(torso,PelvisMorphParameters.Neutral);
        var b=PelvisMeshGenerator.Create(torso,PelvisMorphParameters.Neutral with {LegSpacing=1,Width=1});
        Assert.That(b.Mesh.Indices,Is.EqualTo(a.Mesh.Indices));
        Assert.That(b.LeftPivot.X,Is.GreaterThan(a.LeftPivot.X));
        Assert.That(b.RightPivot.X,Is.LessThan(a.RightPivot.X));
        Assert.Throws<ArgumentException>(()=>PelvisMeshGenerator.Create(TorsoMeshGenerator.Create(),PelvisMorphParameters.Neutral));
    }

    [Test]
    public void EveryPelvisMorphChangesGeometryWithoutChangingTopology()
    {
        var torso=TorsoMeshGenerator.Create(true);
        var p=PelvisMorphParameters.Neutral;
        Func<float,PelvisMorphParameters>[] sliders=[
            v=>p with {Width=v},v=>p with {Depth=v},v=>p with {HipWidth=v},
            v=>p with {ButtockSize=v},v=>p with {ButtockDefinition=v},v=>p with {WaistTaper=v},v=>p with {LegSpacing=v}];
        foreach(var slider in sliders)
        {
            var a=PelvisMeshGenerator.Create(torso,slider(0));var b=PelvisMeshGenerator.Create(torso,slider(1));
            Assert.That(a.Mesh.Indices,Is.EqualTo(b.Mesh.Indices));
            Assert.That(a.Mesh.Vertices.Zip(b.Mesh.Vertices).Max(v=>Vector3.Distance(v.First,v.Second)),Is.GreaterThan(.0001f));
            Assert.That(a.LeftHip.Select(i=>a.Mesh.Vertices[i].X).Min(),Is.GreaterThan(a.RightHip.Select(i=>a.Mesh.Vertices[i].X).Max()));
            Assert.That(b.LeftHip.Select(i=>b.Mesh.Vertices[i].X).Min(),Is.GreaterThan(b.RightHip.Select(i=>b.Mesh.Vertices[i].X).Max()));
        }
    }
}

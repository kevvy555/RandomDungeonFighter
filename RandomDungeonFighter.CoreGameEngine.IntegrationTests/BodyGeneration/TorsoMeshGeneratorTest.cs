using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class TorsoMeshGeneratorTest
{
    [TestCase(false)]
    [TestCase(true)]
    public void OnlyDeclaredSocketsAreOpenAndAllVerticesAreUsed(bool openWaist)
    {
        var torso=TorsoMeshGenerator.Create(openWaist);var mesh=torso.Mesh;
        var edges=new Dictionary<(int,int),int>();
        static (int,int) Key(int x,int y)=>(Math.Min(x,y),Math.Max(x,y));
        for(var i=0;i<mesh.Indices.Count;i+=3)
        {
            var a=mesh.Indices[i];var b=mesh.Indices[i+1];var c=mesh.Indices[i+2];
            Assert.That(Vector3.Cross(mesh.Vertices[b]-mesh.Vertices[a],mesh.Vertices[c]-mesh.Vertices[a]).LengthSquared(),
                Is.GreaterThan(1e-16f));
            foreach(var (x,y) in new[]{(a,b),(b,c),(c,a)})
            {
                var key=Key(x,y);edges[key]=edges.GetValueOrDefault(key)+1;
            }
        }
        var expected=new HashSet<(int,int)>();
        foreach(var loop in new[]{torso.Neck,torso.LeftShoulder,torso.RightShoulder,torso.Waist})
        {
            Assert.That(loop.Distinct().Count(),Is.EqualTo(loop.Count));
            for(var i=0;i<loop.Count;i++)expected.Add(Key(loop[i],loop[(i+1)%loop.Count]));
        }
        Assert.That(edges.Values.All(n=>n is 1 or 2),Is.True);
        Assert.That(edges.Where(e=>e.Value==1).Select(e=>e.Key),Is.EquivalentTo(expected));
        Assert.That(mesh.Indices.Distinct().Count(),Is.EqualTo(mesh.Vertices.Count));
        Assert.That(torso.Neck.Count,Is.EqualTo(64));
        Assert.That(torso.LeftShoulder.Count,Is.EqualTo(32));
        Assert.That(torso.RightShoulder.Count,Is.EqualTo(32));
        Assert.That(torso.Waist.Count,Is.EqualTo(openWaist?64:0));
    }

    [Test]
    public void OpenWaistPreservesExistingSurfaceAndRemovesOnlyTheLowerCap()
    {
        var closed=TorsoMeshGenerator.Create();
        var open=TorsoMeshGenerator.Create(true);
        Assert.That(open.Mesh.Vertices,Is.EqualTo(closed.Mesh.Vertices.Take(closed.Mesh.Vertices.Count-1)));
        Assert.That(open.Mesh.Indices,Is.EqualTo(closed.Mesh.Indices.Take(closed.Mesh.Indices.Count-64*3)));
        Assert.That(open.Neck,Is.EqualTo(closed.Neck));
        Assert.That(open.LeftShoulder,Is.EqualTo(closed.LeftShoulder));
        Assert.That(open.RightShoulder,Is.EqualTo(closed.RightShoulder));
        Assert.That(open.Waist.All(i=>open.Mesh.Vertices[i].Y==0),Is.True);
    }

    [Test]
    public void NeutralTorsoIsDeterministicAndBilaterallySymmetric()
    {
        var a=TorsoMeshGenerator.Create();var b=TorsoMeshGenerator.Create();
        Assert.That(a.Mesh.Vertices,Is.EqualTo(b.Mesh.Vertices));
        Assert.That(a.Mesh.Indices,Is.EqualTo(b.Mesh.Indices));
        Assert.That(a.Mesh.Normals(a.Mesh.Vertices).All(MorphMesh.Finite),Is.True);
        Assert.That(a.Mesh.Vertices.Max(p=>p.X),Is.EqualTo(-a.Mesh.Vertices.Min(p=>p.X)).Within(1e-6f));
        var left=a.LeftShoulder.Select(i=>a.Mesh.Vertices[i]).ToArray();
        var right=a.RightShoulder.Select(i=>a.Mesh.Vertices[i]).ToArray();
        foreach(var p in left)
            Assert.That(right.Min(q=>Vector3.Distance(new Vector3(-p.X,p.Y,p.Z),q)),Is.LessThan(1e-6f));
        Assert.That(a.Mesh.Vertices.Max(p=>p.Y),Is.EqualTo(.60f).Within(1e-6f));
    }
}

using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class ArachnidBodyMeshGeneratorTest
{
    [TestCase(2)]
    [TestCase(4)]
    [TestCase(8)]
    public void HasOnlyDeclaredSocketsAndExactPedicelSeams(int pairs)
    {
        var topology=CreatureTopology.Arachnid with {LegPairs=pairs};
        var g=ArachnidBodyMeshGenerator.Create(topology,ArachnidBodyMorph.Neutral);
        Assert.That(g.Sockets.Count,Is.EqualTo(pairs*2));
        Assert.That(g.Sockets.Select(x=>(x.Pair,x.Side)).Distinct().Count(),Is.EqualTo(pairs*2));
        Assert.That(g.Sockets.All(s=>s.Boundary.Count==12),Is.True);
        CheckBoundaries(g.Carapace,g.Sockets.Select(x=>x.Boundary).Append(g.RearBoundary));
        CheckBoundaries(g.Pedicel.Mesh,new[]{g.Pedicel.Start,g.Pedicel.End});
        CheckBoundaries(g.Abdomen.Mesh,new[]{g.Abdomen.Start});
        Assert.That(BodyBoundaryLoft.Boundary(g.Carapace,g.RearBoundary),
            Is.EqualTo(BodyBoundaryLoft.Boundary(g.Pedicel.Mesh,g.Pedicel.Start)));
        Assert.That(BodyBoundaryLoft.Boundary(g.Pedicel.Mesh,g.Pedicel.End),
            Is.EqualTo(BodyBoundaryLoft.Boundary(g.Abdomen.Mesh,g.Abdomen.Start)));
        foreach(var left in g.Sockets.Where(s=>s.Side==1))
        {
            var right=g.Sockets.Single(s=>s.Pair==left.Pair&&s.Side==-1);
            Assert.That(Vector3.Distance(left.Pivot,new(-right.Pivot.X,right.Pivot.Y,right.Pivot.Z)),Is.LessThan(1e-6f));
        }
    }

    [Test]
    public void EveryBodyMorphChangesShapeAndPreservesTopology()
    {
        var p=ArachnidBodyMorph.Neutral;
        Func<float,ArachnidBodyMorph>[] sliders=[
            v=>p with {CarapaceLength=v},v=>p with {CarapaceWidth=v},v=>p with {CarapaceHeight=v},
            v=>p with {AbdomenLength=v},v=>p with {AbdomenWidth=v},v=>p with {AbdomenHeight=v},
            v=>p with {AbdomenRoundness=v},v=>p with {LegSpacing=v}];
        foreach(var slider in sliders)
        {
            var a=ArachnidBodyMeshGenerator.Create(CreatureTopology.Arachnid,slider(0));
            var b=ArachnidBodyMeshGenerator.Create(CreatureTopology.Arachnid,slider(1));
            var am=new[]{a.Carapace,a.Pedicel.Mesh,a.Abdomen.Mesh};
            var bm=new[]{b.Carapace,b.Pedicel.Mesh,b.Abdomen.Mesh};
            for(var i=0;i<am.Length;i++)Assert.That(bm[i].Indices,Is.EqualTo(am[i].Indices));
            var delta=am.SelectMany(m=>m.Vertices).Zip(bm.SelectMany(m=>m.Vertices)).Max(v=>Vector3.Distance(v.First,v.Second));
            Assert.That(delta,Is.GreaterThan(.0001f));
        }
    }

    private static void CheckBoundaries(MorphMesh mesh,IEnumerable<IReadOnlyList<int>> loops)
    {
        var edges=new Dictionary<(int,int),int>();
        static (int,int) Key(int a,int b)=>(Math.Min(a,b),Math.Max(a,b));
        for(var i=0;i<mesh.Indices.Count;i+=3)
        {
            var a=mesh.Indices[i];var b=mesh.Indices[i+1];var c=mesh.Indices[i+2];
            Assert.That(Vector3.Cross(mesh.Vertices[b]-mesh.Vertices[a],mesh.Vertices[c]-mesh.Vertices[a]).LengthSquared(),Is.GreaterThan(1e-20f));
            foreach(var (x,y) in new[]{(a,b),(b,c),(c,a)})
            {
                var k=Key(x,y);edges[k]=edges.GetValueOrDefault(k)+1;
            }
        }
        var expected=new HashSet<(int,int)>();
        foreach(var loop in loops)
        for(var i=0;i<loop.Count;i++)expected.Add(Key(loop[i],loop[(i+1)%loop.Count]));
        Assert.That(edges.Values.All(n=>n is 1 or 2),Is.True);
        Assert.That(edges.Where(x=>x.Value==1).Select(x=>x.Key),Is.EquivalentTo(expected));
        Assert.That(mesh.Indices.Distinct().Count(),Is.EqualTo(mesh.Vertices.Count));
        Assert.That(mesh.Normals(mesh.Vertices).All(MorphMesh.Finite),Is.True);
    }
}

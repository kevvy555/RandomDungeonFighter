using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class ArachnidLegMeshGeneratorTest
{
    [Test]
    public void AllLegMorphsChangeGeometryWithoutChangingSegmentTopology()
    {
        var body=ArachnidBodyMeshGenerator.Create(CreatureTopology.Arachnid,ArachnidBodyMorph.Neutral);
        var socket=body.Sockets.First();
        var p=ArachnidLegMorph.Neutral;
        Func<float,ArachnidLegMorph>[] controls=[
            v=>p with {Length=v},v=>p with {Thickness=v},v=>p with {Spread=v},v=>p with {Rise=v},
            v=>p with {Coxa=v},v=>p with {Trochanter=v},v=>p with {Femur=v},v=>p with {Patella=v},
            v=>p with {Tibia=v},v=>p with {Metatarsus=v},v=>p with {Tarsus=v}];
        foreach(var control in controls)
        {
            var a=ArachnidLegMeshGenerator.Create(body,socket,4,control(0));
            var b=ArachnidLegMeshGenerator.Create(body,socket,4,control(1));
            Assert.That(a.Segments.Count,Is.EqualTo(7));
            Assert.That(b.Pivots[^1].Y,Is.EqualTo(.025f).Within(1e-6f));
            for(var i=0;i<7;i++)
            {
                Assert.That(a.Segments[i].Mesh.Indices,Is.EqualTo(b.Segments[i].Mesh.Indices));
                if(i>0)Assert.That(BodyBoundaryLoft.Boundary(b.Segments[i-1].Mesh,b.Segments[i-1].End),
                    Is.EqualTo(BodyBoundaryLoft.Boundary(b.Segments[i].Mesh,b.Segments[i].Start)));
            }
            var delta=a.Segments.SelectMany(s=>s.Mesh.Vertices).Zip(b.Segments.SelectMany(s=>s.Mesh.Vertices))
                .Max(v=>Vector3.Distance(v.First,v.Second));
            Assert.That(delta,Is.GreaterThan(.0001f));
        }
    }
}

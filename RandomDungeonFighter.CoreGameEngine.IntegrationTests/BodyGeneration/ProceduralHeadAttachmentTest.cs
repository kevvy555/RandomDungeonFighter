using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class ProceduralHeadAttachmentTest
{
    [Test]
    public void CutHeadAndBridgeHaveOnlyExactNeckBoundary()
    {
        var model=new HeadMorphModel(OvalHeadGenerator.Create(),HeadLandmarks.Default);
        var bodyModel=new UpperBodyModel();var neutral=UpperBodyParameters.Neutral;
        var body=bodyModel.Generate(neutral with {Neck=new(.8f,.9f,.4f)});
        foreach(var p in new[]{HeadParameters.Neutral,HeadParameters.Neutral with {HeadSize=0,ChinSize=1},
            HeadParameters.Neutral with {HeadSize=1,ChinSize=0}})
        {
            var fit=ProceduralHeadAttachment.Create(model,p,body);
            var neck=body.Section(BodySectionId.Neck);
            var neckIndices=body.Neck.Section.End;
            for(var i=0;i<fit.NeckBoundary.Count;i++)
            {
                var j=fit.NeckBoundary[i];
                Assert.That(Vector3.Distance(fit.RestPosition(j),neck.Mesh.Vertices[neckIndices[i]]),Is.LessThan(1e-6f));
                Assert.That(fit.Normals[j],Is.EqualTo(neck.Normals[neckIndices[i]]));
                Assert.That(neck.Weights[neckIndices[i]].Influences.Single().Bone,Is.EqualTo(BodyBoneId.Head));
            }
            var edges=new Dictionary<(int,int),int>();
            static (int,int) Key(int x,int y)=>(Math.Min(x,y),Math.Max(x,y));
            var mesh=fit.Mesh;
            for(var i=0;i<mesh.Indices.Count;i+=3)
            {
                var a=mesh.Indices[i];var b=mesh.Indices[i+1];var c=mesh.Indices[i+2];
                Assert.That(Vector3.Cross(mesh.Vertices[b]-mesh.Vertices[a],mesh.Vertices[c]-mesh.Vertices[a]).LengthSquared(),Is.GreaterThan(1e-18f));
                foreach(var (x,y) in new[]{(a,b),(b,c),(c,a)})
                {
                    var key=Key(x,y);edges[key]=edges.GetValueOrDefault(key)+1;
                }
            }
            var expected=Enumerable.Range(0,fit.NeckBoundary.Count)
                .Select(i=>Key(fit.NeckBoundary[i],fit.NeckBoundary[(i+1)%fit.NeckBoundary.Count]));
            Assert.That(edges.Values.All(n=>n is 1 or 2),Is.True);
            Assert.That(edges.Where(e=>e.Value==1).Select(e=>e.Key),Is.EquivalentTo(expected));
            Assert.That(fit.Normals.All(MorphMesh.Finite),Is.True);
        }
    }

    [Test]
    public void AttachedHeadRetainsFaceVerticesAndRejectsArbitraryImportedTopology()
    {
        var model=new HeadMorphModel(OvalHeadGenerator.Create(),HeadLandmarks.Default);
        var body=new UpperBodyModel().Generate(UpperBodyParameters.Neutral);
        var p=HeadParameters.Neutral with {NoseSize=.9f};
        var fit=ProceduralHeadAttachment.Create(model,p,body);
        Assert.That(fit.Mesh.Vertices.Take(fit.RetainedHeadVertices),
            Is.EqualTo(model.Blend(p).Take(fit.RetainedHeadVertices)));
        Assert.Throws<ArgumentException>(()=>ProceduralHeadAttachment.Create(
            new HeadMorphModel(model.Source,HeadLandmarks.Default,true),p,body));
    }
}

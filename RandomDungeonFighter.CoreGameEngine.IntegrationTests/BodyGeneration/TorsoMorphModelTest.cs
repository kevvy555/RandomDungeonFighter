using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class TorsoMorphModelTest
{
    [Test]
    public void NeutralAndExtremeTargetsKeepTopologyAndAttachmentIndices()
    {
        var model=new TorsoMorphModel();
        var neutral=model.Generate(new Dictionary<TorsoMorph,float>());
        Assert.That(neutral.Mesh.Vertices,Is.EqualTo(model.Source.Mesh.Vertices));
        foreach(var morph in Enum.GetValues<TorsoMorph>())
        {
            var low=model.Generate(new Dictionary<TorsoMorph,float>{{morph,0}});
            var high=model.Generate(new Dictionary<TorsoMorph,float>{{morph,1}});
            Assert.That(low.Mesh.Vertices.Zip(high.Mesh.Vertices).Max(v=>Vector3.Distance(v.First,v.Second)),
                Is.GreaterThan(.0001f),morph.ToString());
            Assert.That(high.Mesh.Indices,Is.EqualTo(neutral.Mesh.Indices));
            Assert.That(high.Mesh.Normals(high.Mesh.Vertices).All(MorphMesh.Finite),Is.True);
            Assert.That(high.Neck,Is.EqualTo(neutral.Neck));
            Assert.That(high.LeftShoulder,Is.EqualTo(neutral.LeftShoulder));
            Assert.That(high.RightShoulder,Is.EqualTo(neutral.RightShoulder));
        }
        Assert.That(model.Generate(new Dictionary<TorsoMorph,float>()).Mesh.Vertices,
            Is.EqualTo(neutral.Mesh.Vertices));
    }

    [Test]
    public void OpenWaistFollowsMorphsWithoutChangingBoundaryTopology()
    {
        var model=new TorsoMorphModel(TorsoMeshGenerator.Create(true));
        var low=model.Generate(new Dictionary<TorsoMorph,float>{{TorsoMorph.PelvisWidth,0}});
        var high=model.Generate(new Dictionary<TorsoMorph,float>{{TorsoMorph.PelvisWidth,1}});
        Assert.That(low.Waist,Is.EqualTo(high.Waist));
        Assert.That(high.Mesh.Indices,Is.EqualTo(low.Mesh.Indices));
        var a=BodyBoundaryLoft.Boundary(low.Mesh,low.Waist);
        var b=BodyBoundaryLoft.Boundary(high.Mesh,high.Waist);
        Assert.That(b.Max(p=>p.X),Is.GreaterThan(a.Max(p=>p.X)));
        Assert.That(a.All(MorphMesh.Finite)&&b.All(MorphMesh.Finite),Is.True);
    }

    [Test]
    public void MorphsAreIndependentOfDictionaryOrderAndLengthMovesSockets()
    {
        var model=new TorsoMorphModel();
        var a=model.Generate(new Dictionary<TorsoMorph,float>{
            {TorsoMorph.Height,1},{TorsoMorph.ShoulderWidth,0},{TorsoMorph.MuscleMass,.9f}});
        var b=model.Generate(new Dictionary<TorsoMorph,float>{
            {TorsoMorph.MuscleMass,.9f},{TorsoMorph.ShoulderWidth,0},{TorsoMorph.Height,1}});
        Assert.That(a.Mesh.Vertices,Is.EqualTo(b.Mesh.Vertices));
        Assert.That(a.Neck.Min(i=>a.Mesh.Vertices[i].Y),Is.EqualTo(.708f).Within(1e-5f));
        var mass=model.Generate(new Dictionary<TorsoMorph,float>{{TorsoMorph.MuscleMass,1}});
        var definition=model.Generate(new Dictionary<TorsoMorph,float>{{TorsoMorph.MuscleDefinition,1}});
        Assert.That(mass.Mesh.Vertices,Is.Not.EqualTo(definition.Mesh.Vertices));
        Assert.Throws<ArgumentOutOfRangeException>(()=>model.Generate(new Dictionary<TorsoMorph,float>{{TorsoMorph.Height,float.NaN}}));
        Assert.Throws<ArgumentOutOfRangeException>(()=>model.Generate(new Dictionary<TorsoMorph,float>{{(TorsoMorph)999,.5f}}));
    }
}

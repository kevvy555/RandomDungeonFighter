using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class FantasyHumanoidShapeTest
{
    [Test]
    public void EveryFantasyControlChangesShapeAndPreservesIndices()
    {
        var body=new UpperBodyModel().Generate(UpperBodyParameters.Neutral with {Lower=LowerBodyParameters.Neutral});
        var head=new HeadMorphModel(OvalHeadGenerator.Create(),HeadLandmarks.Default);
        var source=HumanoidCreatureGeometry.Create(body,head,HeadParameters.Neutral);
        var p=FantasyHumanoidMorph.Neutral;
        Assert.That(FantasyHumanoidShape.Apply(source,p),Is.SameAs(source));
        Func<float,FantasyHumanoidMorph>[] controls=[
            v=>p with {Height=v},v=>p with {Bulk=v},v=>p with {UpperBody=v},v=>p with {Hunch=v},
            v=>p with {ArmLength=v},v=>p with {ForearmMass=v},v=>p with {HandMass=v},v=>p with {LegMass=v},
            v=>p with {FootMass=v},v=>p with {SkullWidth=v},v=>p with {SkullLength=v},v=>p with {Brow=v},
            v=>p with {Jaw=v},v=>p with {Muzzle=v},v=>p with {EarPoint=v}];
        foreach(var control in controls)
        {
            var a=FantasyHumanoidShape.Apply(source,control(0));var b=FantasyHumanoidShape.Apply(source,control(1));
            foreach(var section in source.Sections)
                Assert.That(a.Section(section.Index).Mesh.Indices,Is.EqualTo(b.Section(section.Index).Mesh.Indices));
            Assert.That(a.Sections.SelectMany(s=>s.Mesh.Vertices).Zip(b.Sections.SelectMany(s=>s.Mesh.Vertices))
                .Max(v=>Vector3.Distance(v.First,v.Second)),Is.GreaterThan(.0001f));
        }
        Assert.Throws<ArgumentOutOfRangeException>(()=>FantasyHumanoidShape.Apply(source,p with {Bulk=float.NaN}));
    }
}

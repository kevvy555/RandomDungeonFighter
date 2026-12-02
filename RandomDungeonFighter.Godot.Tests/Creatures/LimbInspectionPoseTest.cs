using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

namespace RandomDungeonFighter.Godot.Tests.Creatures;

public sealed class LimbInspectionPoseTest
{
    [Test]
    public void EverySpeciesPreviewMatchesNativeWorldSamplingWithoutDiagnosticOffsets()
    {
        var store=new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        foreach(var species in store.AllSpecies)
        {
            var creature=new Character();
            creature.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
            var layout=CreatureRigLayout.Build(creature.BodyParts);
            var world=new CreaturePosePlayer(layout);
            var preview=new CreaturePosePlayer(layout);
            var offsets=new Dictionary<EntityId,(float,float,float)>();
            foreach(var frame in new CreatureMotionFrame[]
            {
                new(.1f,0,true),new(.1f,4,true),new(.1f,4,true),
                new(.1f,0,false,.5f),new(.1f,0,false),
                new(.1f,0,true),new(.1f,0,true,KickSide:0,KickProgress:.5f),
                new(.1f,0,true,NodProgress:.5f)
            })
            {
                var legacy=world.Step(frame);
                var native=world.SampleNativeLocomotion(frame,null);
                var expected=PhysicalRigSnapshot.Create(creature,layout,species,legacy,
                    world.GroundContact,frame.KickSide,nativePose:native);
                var actual=LimbInspectionPose.Sample(creature,layout,species,preview,frame,null,offsets);
                Assert.That(actual.Joints.Select(j=>j.MeshTransform),
                    Is.EqualTo(expected.Joints.Select(j=>j.MeshTransform)),species.SpeciesId);
                Assert.That(actual.Joints.Select(j=>j.Visible),Is.EqualTo(expected.Joints.Select(j=>j.Visible)));
                Assert.That(actual.KickSide,Is.EqualTo(expected.KickSide));
                Assert.That(actual.BobScale,Is.EqualTo(1));
            }
        }
    }

    [Test]
    public void NativeDiagnosticOffsetsChangeOnlyTheSelectedLocalJointAndRemainBounded()
    {
        var species=InitialSpeciesData.Human.Definition;
        var creature=new Character();
        creature.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        var arm=layout.Parts.First(p=>p.Part.PartType==BodyPartType.UpperArm);
        var offsets=new Dictionary<EntityId,(float,float,float)>{{arm.Part.ComponentId,(0,20,0)}};
        var frame=new CreatureMotionFrame(.1f,4,true);
        var actual=LimbInspectionPose.Sample(creature,layout,species,new CreaturePosePlayer(layout),frame,null,offsets);
        var expected=LimbInspectionPose.Sample(creature,layout,species,new CreaturePosePlayer(layout),frame,null,
            new Dictionary<EntityId,(float,float,float)>());
        var selected=actual.Joints.Single(j=>j.Layout.Part.ComponentId==arm.Part.ComponentId);
        Assert.That(selected.Local.Rotation.X,Is.LessThan(-1));
        Assert.That(selected.Local.Translation,Is.EqualTo(Vector3.Zero));
        foreach(var joint in actual.Joints.Where(j=>j.Layout.Part.ComponentId!=arm.Part.ComponentId))
            Assert.That(joint.Local,Is.EqualTo(expected.Joints.Single(j=>j.Layout.Part.ComponentId==joint.Layout.Part.ComponentId).Local));
        Assert.That(creature.BodyParts.Count,Is.EqualTo(layout.Parts.Count+creature.BodyParts.Count(p=>p.IsOrgan)));
    }
}

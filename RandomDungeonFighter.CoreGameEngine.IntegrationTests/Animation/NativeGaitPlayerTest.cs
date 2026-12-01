using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class NativeGaitPlayerTest
{
    private static (Character Creature,CreatureRigLayout Layout) Fixture(SpeciesDefinition species)
    {
        var c=new Character();c.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        return(c,CreatureRigLayout.Build(c.BodyParts));
    }

    [Test]
    public void GaitCounterSwingsAndNeverHyperextendsKneesOrStretchesLimbs()
    {
        var species=InitialSpeciesData.Human.Definition;
        var (creature,layout)=Fixture(species);
        var gait=new NativeGaitPlayer(layout,new WalkTuning{ReferenceSpeed=6});
        for(var i=0;i<120;i++)
        {
            var native=gait.Step(new CreatureMotionFrame(1f/60,6,true){LocalTravel=Vector2.UnitY});
            Assert.That(native.TryGet(BodyPartType.UpperLeg,0,out var left),Is.True);
            Assert.That(native.TryGet(BodyPartType.UpperLeg,1,out var right),Is.True);
            native.TryGet(BodyPartType.UpperArm,0,out var arm);
            Assert.That(left.Flexion,Is.EqualTo(-right.Flexion).Within(.00001));
            Assert.That(arm.Flexion*left.Flexion,Is.LessThanOrEqualTo(.000001));
            var snap=PhysicalRigSnapshot.Create(creature,layout,species,null,gait.GroundContact,nativePose:native);
            Assert.That(snap.BobScale,Is.EqualTo(1));
            foreach(var knee in snap.Joints.Where(j=>j.Layout.Part.PartType==BodyPartType.LowerLeg))
            {
                Assert.That(knee.Local.Rotation.X,Is.InRange(0,2.4f));
                var a=Vector3.Transform(new(0,.5f,0),knee.MeshTransform);
                var b=Vector3.Transform(new(0,-.5f,0),knee.MeshTransform);
                Assert.That(Vector3.Distance(a,b),Is.EqualTo(knee.Layout.Size.Y).Within(.00001));
            }
            Assert.That(gait.GroundContact.GetLegState(0)==LegPlantState.Planted||
                        gait.GroundContact.GetLegState(1)==LegPlantState.Planted,Is.True);
        }
        var before=gait.Weight;
        gait.Step(new CreatureMotionFrame(.01f,0,true));
        Assert.That(gait.Weight,Is.LessThan(before).And.GreaterThan(0));
        gait.Step(new CreatureMotionFrame(.3f,0,true));
        Assert.That(gait.Weight,Is.Zero);
    }

    [Test]
    public void BackwardAndStrafeUseAnatomicalDirectionInsteadOfReversingHinges()
    {
        var (_,layout)=Fixture(InitialSpeciesData.Human.Definition);
        NativeCreaturePose Pose(Vector2 dir)
        {
            var g=new NativeGaitPlayer(layout,new WalkTuning{ReferenceSpeed=6});
            return g.Step(new CreatureMotionFrame(.5f,6,true){LocalTravel=dir});
        }
        var forward=Pose(Vector2.UnitY);var backward=Pose(-Vector2.UnitY);var strafe=Pose(Vector2.UnitX);
        forward.TryGet(BodyPartType.UpperLeg,0,out var a);backward.TryGet(BodyPartType.UpperLeg,0,out var b);
        strafe.TryGet(BodyPartType.UpperLeg,0,out var s);
        Assert.That(a.Flexion,Is.EqualTo(-b.Flexion).Within(.00001));
        Assert.That(s.Flexion,Is.Zero.Within(.00001));
        Assert.That(Math.Abs(s.Abduction-.035f),Is.GreaterThan(.1f));
    }

    [Test]
    public void MultiLegContactUsesStableSlotsAndSeveredBranchCannotPlant()
    {
        var store=new SpeciesDefinitionStore();InitialSpeciesData.SeedAll(store);
        var species=store.AllSpecies.Single(s=>s.SpeciesId=="orc_spider");
        var (_,layout)=Fixture(species);
        layout.Parts.Single(p=>p.Part.PartType==BodyPartType.UpperLeg&&p.PoseIndex==2).Part.IsSevered=true;
        var gait=new NativeGaitPlayer(layout,new WalkTuning());
        gait.Step(new CreatureMotionFrame(.2f,0,true));
        Assert.That(gait.GroundContact.GetLegState(2),Is.EqualTo(LegPlantState.Airborne));
        Assert.That(gait.GroundContact.GetLegState(0),Is.EqualTo(LegPlantState.Planted));
        gait.Step(new CreatureMotionFrame(.1f,5,false));
        Assert.That(gait.GroundContact.IsAirborne,Is.True);
    }
}

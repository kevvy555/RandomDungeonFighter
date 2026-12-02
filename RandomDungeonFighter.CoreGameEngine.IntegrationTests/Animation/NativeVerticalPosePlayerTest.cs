using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class NativeVerticalPosePlayerTest
{
    private static (Character Creature,CreatureRigLayout Layout,SpeciesDefinition Species) Fixture()
    {
        var species=InitialSpeciesData.Human.Definition;
        var c=new Character();c.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        return(c,CreatureRigLayout.Build(c.BodyParts),species);
    }

    [Test]
    public void AirborneAndClimbNeverPlantFeetOrScaleBonesAndLandingTriggersOnlyOnce()
    {
        var (creature,layout,species)=Fixture();
        var player=new CreaturePosePlayer(layout);
        PhysicalRigSnapshot Sample(PhysicalGroundState state,bool supported,float speed,float? progress=null,float seconds=.1f)
        {
            var frame=new CreatureMotionFrame(seconds,4,supported,progress){MotionState=state,VerticalSpeed=speed};
            var legacy=player.Step(frame);
            var native=player.SampleNativeLocomotion(frame,null);
            Assert.That(native,Is.Not.Null);
            var snap=PhysicalRigSnapshot.Create(creature,layout,species,legacy,player.GroundContact,nativePose:native);
            Assert.That(snap.BobScale,Is.EqualTo(1));
            foreach(var j in snap.Joints.Where(j=>j.Visible))
            {
                Assert.That(j.Local.Translation,Is.EqualTo(Vector3.Zero));
                Assert.That(Vector3.Distance(Vector3.Transform(new(0,.5f,0),j.MeshTransform),
                    Vector3.Transform(new(0,-.5f,0),j.MeshTransform)),Is.EqualTo(j.Layout.Size.Y).Within(.00001));
            }
            return snap;
        }
        Sample(PhysicalGroundState.Grounded,true,0);Assert.That(player.LandedThisFrame,Is.False);
        foreach(var (state,velocity,progress) in new (PhysicalGroundState,float,float?)[]
        {
            (PhysicalGroundState.Jumping,3,.2f),(PhysicalGroundState.Jumping,0,.5f),
            (PhysicalGroundState.Falling,-6,null),(PhysicalGroundState.Falling,-6,null)
        })
        {
            Sample(state,false,velocity,progress);
            Assert.That(player.GroundContact.IsAirborne,Is.True);Assert.That(player.LandedThisFrame,Is.False);
        }
        var landed=Sample(PhysicalGroundState.Grounded,true,0);
        Assert.That(player.LandedThisFrame,Is.True);
        Assert.That(landed.Joints.First(j=>j.Layout.Part.PartType==BodyPartType.LowerLeg).Local.Rotation.X,Is.GreaterThan(.4f));
        Sample(PhysicalGroundState.Grounded,true,0);Assert.That(player.LandedThisFrame,Is.False);
        Sample(PhysicalGroundState.Climbing,false,2);Assert.That(player.GroundContact.IsAirborne,Is.True);
        Sample(PhysicalGroundState.Grounded,true,0);Assert.That(player.LandedThisFrame,Is.False);
    }

    [Test]
    public void ClimbCadenceUsesAcceptedSignedTravelAndStopsWhenBlocked()
    {
        var (_,layout,_)=Fixture();
        var player=new NativeVerticalPosePlayer(layout.Parts);
        void Sample(float seconds,float speed)=>player.Apply(new NativeCreaturePose(),
            new CreatureMotionFrame(seconds,0,false){MotionState=PhysicalGroundState.Climbing,VerticalSpeed=speed});
        Sample(.1f,1);var phase=player.ClimbPhase;Assert.That(phase,Is.EqualTo(.2f).Within(.00001));
        Sample(1,0);Assert.That(player.ClimbPhase,Is.EqualTo(phase));
        Sample(.1f,-1);Assert.That(player.ClimbPhase,Is.EqualTo(0).Within(.00001));
    }

    [Test]
    public void FirstAirborneFrameAfterRestoreDoesNotInventLanding()
    {
        var (_,layout,_)=Fixture();
        var p=new NativeVerticalPosePlayer(layout.Parts);
        p.Apply(new NativeCreaturePose(),new CreatureMotionFrame(0,0,false,.5f){MotionState=PhysicalGroundState.Jumping});
        Assert.That(p.LandedThisFrame,Is.False);
        p.Apply(new NativeCreaturePose(),new CreatureMotionFrame(.1f,0,false){MotionState=PhysicalGroundState.Falling,VerticalSpeed=-2});
        Assert.That(p.LandedThisFrame,Is.False);
    }
}

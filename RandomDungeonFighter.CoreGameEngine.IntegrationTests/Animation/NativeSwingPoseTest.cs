using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Animation.Clips;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class NativeSwingPoseTest
{
    [TestCase(0,GripStyle.OneHandLight)]
    [TestCase(1,GripStyle.OneHandHeavy)]
    public void SwingUsesActualArmChainAndPreservesBoneLength(int side,GripStyle style)
    {
        var creature=new Character();
        var species=InitialSpeciesData.Human.Definition;
        creature.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        var hand=layout.Parts.Single(p=>p.Part.PartType==BodyPartType.Hand&&p.PoseIndex==side);
        var grip=new EquippedGripAssessment(style,new[]{hand.Part.ComponentId});
        var player=new CreaturePosePlayer(layout);
        var impact=SwingClipFactory.Timing(style).ImpactFraction;
        var frame=new CreatureMotionFrame(.1f,0,true,SwingProgress:impact){LocalAim=Vector3.UnitZ,SwingImpactFraction=impact};
        var legacy=player.Step(frame,grip);
        var native=player.SampleNativeLocomotion(frame,grip)!;
        var snapshot=PhysicalRigSnapshot.Create(creature,layout,species,legacy,player.GroundContact,nativePose:native);
        var upper=snapshot.Joints.Single(j=>j.Layout.Part.PartType==BodyPartType.UpperArm&&j.Layout.PoseIndex==side);
        var lower=snapshot.Joints.Single(j=>j.Layout.Part.PartType==BodyPartType.LowerArm&&j.Layout.PoseIndex==side);
        var other=snapshot.Joints.Single(j=>j.Layout.Part.PartType==BodyPartType.UpperArm&&j.Layout.PoseIndex!=side);
        Assert.That(upper.Local.Rotation.X,Is.EqualTo(-1.22f).Within(.00001));
        Assert.That(lower.Local.Rotation.X,Is.EqualTo(-.14f).Within(.00001));
        Assert.That(other.Local.Rotation.X,Is.Zero.Within(.00001));
        Assert.That(upper.Local.Translation,Is.EqualTo(Vector3.Zero));
        Assert.That(lower.Local.Translation,Is.EqualTo(Vector3.Zero));
        Assert.That(Vector3.Distance(upper.JointTransform.Translation,lower.JointTransform.Translation),Is.EqualTo(lower.Layout.Pivot.Length()).Within(.00001));
        var wrist=snapshot.Joints.Single(j=>j.Layout.Part.ComponentId==hand.Part.ComponentId);
        Assert.That(wrist.JointTransform.Translation.Z,Is.GreaterThan(upper.JointTransform.Translation.Z));
    }

    [Test]
    public void WindupImpactAndRecoveryAreContinuousAndAimAffectsNativeAxes()
    {
        var creature=new Character();creature.SetBodyParts(new SpeciesBodyGenerator().Generate(InitialSpeciesData.Human.Definition,42));
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        var hand=layout.Parts.First(p=>p.Part.PartType==BodyPartType.Hand);
        var grip=new EquippedGripAssessment(GripStyle.TwoHandHeavy,layout.Parts.Where(p=>p.Part.PartType==BodyPartType.Hand).Select(p=>p.Part.ComponentId).ToArray());
        var impact=SwingClipFactory.Timing(grip.Style).ImpactFraction;
        NativeJointAngles Sample(float progress,Vector3 aim)
        {
            var pose=new NativeCreaturePose();pose.Set(BodyPartType.UpperArm,hand.PoseIndex,new(.2f,.1f));
            NativeSwingPose.Apply(pose,layout.Parts,grip,progress,aim,impact);
            pose.TryGet(BodyPartType.UpperArm,hand.PoseIndex,out var a);return a;
        }
        Assert.That(Sample(0,Vector3.UnitZ).Flexion,Is.EqualTo(.2f));
        Assert.That(Sample(1,Vector3.UnitZ).Flexion,Is.EqualTo(.2f));
        Assert.That(Sample(impact-.2f,Vector3.UnitZ).Flexion,Is.GreaterThan(Sample(impact,Vector3.UnitZ).Flexion));
        Assert.That(Sample(impact,new(0,.5f,1)).Flexion,Is.GreaterThan(Sample(impact,Vector3.UnitZ).Flexion));
        Assert.That(Math.Abs(Sample(impact,new(.5f,0,1)).Twist),Is.GreaterThan(.1f));
        Assert.That(Math.Abs(Sample(impact-.0001f,Vector3.UnitZ).Flexion-Sample(impact+.0001f,Vector3.UnitZ).Flexion),Is.LessThan(.001));
    }
}

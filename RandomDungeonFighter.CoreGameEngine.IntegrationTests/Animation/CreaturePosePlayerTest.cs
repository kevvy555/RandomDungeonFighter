using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Animation.Clips;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class CreaturePosePlayerTest
{
    [Test]
    public void LiveWalkTuningChangesPhaseStrideAndBobAndResetsAtIdle()
    {
        var torso=new BodyPartComponent(EntityId.New(),new("Torso"),BodyPartType.Torso,.2,.3,.2);
        var tuning=new WalkTuning{ReferenceSpeed=10,StrideAmplitude=.2f,BobAmplitude=.1f};
        var player=new CreaturePosePlayer(CreatureRigLayout.Build(new[]{torso}),tuning);
        player.Step(new CreatureMotionFrame(.25f,10,true));
        Assert.That(player.WalkPhase,Is.EqualTo(.25f).Within(1e-5));
        Assert.That(player.StrideMultiplier,Is.EqualTo(1.2f).Within(1e-5));
        Assert.That(player.BobScale,Is.EqualTo(1.1f).Within(1e-5));
        tuning.ReferenceSpeed=20;
        player.Step(new CreatureMotionFrame(.25f,10,true));
        Assert.That(player.WalkPhase,Is.EqualTo(.375f).Within(1e-5));
        player.Step(new CreatureMotionFrame(.1f,0,true));
        Assert.That(player.StrideMultiplier,Is.EqualTo(1));
        Assert.That(player.BobScale,Is.EqualTo(1));
    }

    [Test]
    public void WalkTuningIsInstanceOwnedClampedAndRejectsNonFiniteValues()
    {
        var a=new WalkTuning();var b=new WalkTuning();
        a.ReferenceSpeed=100;a.StrideAmplitude=-1;a.BobAmplitude=2;
        Assert.That(a.ReferenceSpeed,Is.EqualTo(20));
        Assert.That(a.StrideAmplitude,Is.Zero);
        Assert.That(a.BobAmplitude,Is.EqualTo(1));
        Assert.That(b.ReferenceSpeed,Is.EqualTo(9));
        Assert.Throws<ArgumentOutOfRangeException>(()=>a.ReferenceSpeed=float.NaN);
        a.Reset();
        Assert.That(a.BobAmplitude,Is.EqualTo(.018f));
    }

    [Test]
    public void HeadNodSamplesCanonicalDoubleNodWithoutChangingOtherParts()
    {
        var torso=new BodyPartComponent(EntityId.New(),new("Torso"),BodyPartType.Torso,.2,.3,.2);
        var head=new BodyPartComponent(EntityId.New(),new("Head"),BodyPartType.Head,.2,.2,.2);
        var layout=CreatureRigLayout.Build(new[]{torso,head});
        var player=new CreaturePosePlayer(layout);
        var baseline=player.Step(new CreatureMotionFrame(0,0,true));
        baseline.TryGetPartPose(BodyPartType.Head,0,out var rest);
        baseline.TryGetPartPose(BodyPartType.Torso,0,out var restTorso);
        foreach(var phase in new[]{.25f,.75f})
        {
            var pose=player.Step(new CreatureMotionFrame(0,0,true,NodProgress:phase));
            Assert.That(pose.TryGetPartPose(BodyPartType.Head,0,out var nod),Is.True);
            Assert.That(nod.PitchRadians-rest.PitchRadians,Is.EqualTo(28*MathF.PI/180).Within(1e-5));
            pose.TryGetPartPose(BodyPartType.Torso,0,out var actualTorso);
            Assert.That(actualTorso,Is.EqualTo(restTorso));
        }
        var finished=player.Step(new CreatureMotionFrame(0,0,true));
        finished.TryGetPartPose(BodyPartType.Head,0,out var end);
        Assert.That(end.PitchRadians,Is.EqualTo(rest.PitchRadians));
    }

    [TestCase(0)]
    [TestCase(1)]
    public void LegacyKickUsesOnlySelectedLegAndReturnsToLocomotion(int side)
    {
        BodyPartComponent Part(BodyPartType type,int index)=>new(EntityId.New(),new(type.ToString()),type,.2,.3,.2)
            {SideIndex=index};
        var layout=CreatureRigLayout.Build(new[]{Part(BodyPartType.Torso,0),
            Part(BodyPartType.UpperLeg,0),Part(BodyPartType.LowerLeg,0),Part(BodyPartType.Foot,0),
            Part(BodyPartType.UpperLeg,1),Part(BodyPartType.LowerLeg,1),Part(BodyPartType.Foot,1)});
        var basePlayer=new CreaturePosePlayer(layout);
        var actionPlayer=new CreaturePosePlayer(layout);
        var rest=basePlayer.Step(new CreatureMotionFrame(0,0,true));
        var action=actionPlayer.Step(new CreatureMotionFrame(0,0,true,KickSide:side,
            KickProgress:.24f/LegKickClipFactory.DurationSeconds));
        rest.TryGetPartPose(BodyPartType.UpperLeg,side,out var before);
        Assert.That(action.TryGetPartPose(BodyPartType.UpperLeg,side,out var after),Is.True);
        Assert.That(after.PitchRadians-before.PitchRadians,Is.EqualTo(LegKickClipFactory.ExtensionPitchRad).Within(1e-5));
        rest.TryGetPartPose(BodyPartType.UpperLeg,1-side,out var otherBefore);
        action.TryGetPartPose(BodyPartType.UpperLeg,1-side,out var otherAfter);
        Assert.That(otherAfter.PitchRadians,Is.EqualTo(otherBefore.PitchRadians));
        var finished=actionPlayer.Step(new CreatureMotionFrame(0,0,true));
        finished.TryGetPartPose(BodyPartType.UpperLeg,side,out var end);
        Assert.That(end.PitchRadians,Is.EqualTo(before.PitchRadians));
    }
}

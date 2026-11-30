using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Animation.Clips;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class CreaturePosePlayerTest
{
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

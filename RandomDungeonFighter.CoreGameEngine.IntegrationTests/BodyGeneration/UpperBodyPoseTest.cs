using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class UpperBodyPoseTest
{
    [Test]
    public void PresetsAreBoundedAndMoveRealBones()
    {
        var body=new UpperBodyModel().Generate(UpperBodyParameters.Neutral);
        var rest=body.Skeleton.Bones[(int)BodyBoneId.LeftHand].Pivot;
        foreach(var preset in Enum.GetValues<UpperBodyPosePreset>())
        {
            var pose=UpperBodyPose.Preset(preset);
            var matrices=body.Skeleton.SkinMatrices(pose.Rotations(body.Skeleton));
            var point=Vector3.Transform(rest,matrices[(int)BodyBoneId.LeftHand]);
            Assert.That(MorphMesh.Finite(point),Is.True);
            if(preset==UpperBodyPosePreset.Neutral)
                Assert.That(Vector3.Distance(point,rest),Is.LessThan(1e-6f));
            else Assert.That(Vector3.Distance(point,rest),Is.GreaterThan(.05f));
        }
    }

    [Test]
    public void InvalidPoseLimitsFailAndLeftPoseDoesNotMoveRightArm()
    {
        var body=new UpperBodyModel().Generate(UpperBodyParameters.Neutral);
        var pose=UpperBodyPose.Neutral with {Left=new(ElbowBend:100)};
        var matrices=body.Skeleton.SkinMatrices(pose.Rotations(body.Skeleton));
        var right=body.Skeleton.Bones[(int)BodyBoneId.RightHand].Pivot;
        Assert.That(Vector3.Distance(right,Vector3.Transform(right,matrices[(int)BodyBoneId.RightHand])),Is.LessThan(1e-6f));
        Assert.Throws<ArgumentOutOfRangeException>(()=>(pose with {Left=new(ElbowBend:200)}).Rotations(body.Skeleton));
        Assert.Throws<ArgumentOutOfRangeException>(()=>(pose with {NeckTurn=float.NaN}).Rotations(body.Skeleton));
    }
}

using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class LowerBodyPosesTest
{
    [Test]
    public void IndependentLegPoseMovesOnlySelectedLegAndRejectsInvalidLimits()
    {
        var body=new UpperBodyModel().Generate(UpperBodyParameters.Neutral with {Lower=LowerBodyParameters.Neutral});
        var p=UpperBodyPose.Neutral with {LeftLeg=new(HipFlexion:45,KneeFlexion:80,AnkleFlexion:20)};
        var skin=body.Skeleton.SkinMatrices(p.Rotations(body.Skeleton));
        var left=body.Skeleton.Bones[(int)BodyBoneId.LeftFoot].Pivot;
        var right=body.Skeleton.Bones[(int)BodyBoneId.RightFoot].Pivot;
        Assert.That(Vector3.Distance(left,Vector3.Transform(left,skin[(int)BodyBoneId.LeftFoot])),Is.GreaterThan(.05f));
        Assert.That(Vector3.Distance(right,Vector3.Transform(right,skin[(int)BodyBoneId.RightFoot])),Is.LessThan(1e-6f));
        Assert.Throws<ArgumentOutOfRangeException>(()=>(p with {LeftLeg=new(KneeFlexion:200)}).Rotations(body.Skeleton));
        Assert.Throws<ArgumentOutOfRangeException>(()=>LowerBodyPoses.Sample(LowerBodyMotion.Walking,float.NaN));
    }
}

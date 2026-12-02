using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class TwoLinkIkTest
{
    [TestCase(0f,-.55f,.1f)]
    [TestCase(.2f,-.5f,.25f)]
    [TestCase(-.2f,-.4f,-.2f)]
    public void ReachableTargetPreservesBothBoneLengths(float x,float y,float z)
    {
        var root=new Vector3(.1f,.3f,-.2f);
        var target=root+new Vector3(x,y,z);
        var solution=TwoLinkIk.Solve(root,target,Vector3.UnitZ,.4f,.35f);
        Assert.That(solution.TargetClamped,Is.False);
        Assert.That(Vector3.Distance(solution.Middle,root),Is.EqualTo(.4f).Within(.00001));
        Assert.That(Vector3.Distance(solution.Middle,solution.End),Is.EqualTo(.35f).Within(.00001));
        Assert.That(Vector3.Distance(solution.End,target),Is.LessThan(.00001f));
        Assert.That(solution.Flexion,Is.InRange(0,2.4f));
    }

    [Test]
    public void PoleControlsKneeDirectionWithoutChangingEndTarget()
    {
        var target=new Vector3(0,-.5f,0);
        var forward=TwoLinkIk.Solve(Vector3.Zero,target,Vector3.UnitZ,.4f,.4f);
        var backward=TwoLinkIk.Solve(Vector3.Zero,target,-Vector3.UnitZ,.4f,.4f);
        Assert.That(forward.Middle.Z,Is.GreaterThan(0));
        Assert.That(forward.Middle.Z,Is.EqualTo(-backward.Middle.Z).Within(.00001));
        Assert.That(forward.End,Is.EqualTo(backward.End));
        Assert.That(forward.Flexion,Is.EqualTo(backward.Flexion));
    }

    [Test]
    public void UnreachableAndOverfoldedTargetsClampToJointLimits()
    {
        var far=TwoLinkIk.Solve(Vector3.Zero,new(0,-4,0),Vector3.UnitZ,.4f,.3f,.2f,1.4f);
        var close=TwoLinkIk.Solve(Vector3.Zero,Vector3.Zero,Vector3.UnitZ,.4f,.3f,.2f,1.4f);
        Assert.That(far.TargetClamped,Is.True);Assert.That(close.TargetClamped,Is.True);
        Assert.That(far.Flexion,Is.EqualTo(.2f).Within(.00001));
        Assert.That(close.Flexion,Is.EqualTo(1.4f).Within(.00001));
        foreach(var sample in new[]{far,close})
        {
            Assert.That(sample.Middle.Length(),Is.EqualTo(.4f).Within(.00001));
            Assert.That(Vector3.Distance(sample.Middle,sample.End),Is.EqualTo(.3f).Within(.00001));
        }
    }

    [Test]
    public void StraightParallelPoleAndFoldedEqualLinksStayFinite()
    {
        var straight=TwoLinkIk.Solve(Vector3.Zero,new(0,-1,0),-Vector3.UnitY,.5f,.5f);
        Assert.That(straight.Middle,Is.EqualTo(new Vector3(0,-.5f,0)));
        Assert.That(straight.Flexion,Is.EqualTo(0).Within(.00001));
        var folded=TwoLinkIk.Solve(Vector3.Zero,Vector3.Zero,Vector3.UnitZ,.5f,.5f,0,MathF.PI);
        Assert.That(folded.Middle.Length(),Is.EqualTo(.5f).Within(.00001));
        Assert.That(folded.End.Length(),Is.LessThan(.00001f));
        Assert.That(folded.Flexion,Is.EqualTo(MathF.PI).Within(.00001));
        Assert.Throws<ArgumentOutOfRangeException>(()=>TwoLinkIk.Solve(Vector3.Zero,new(float.NaN,0,0),Vector3.UnitZ,.5f,.5f));
        Assert.Throws<ArgumentOutOfRangeException>(()=>TwoLinkIk.Solve(Vector3.Zero,Vector3.One,Vector3.UnitZ,0,.5f));
    }
}

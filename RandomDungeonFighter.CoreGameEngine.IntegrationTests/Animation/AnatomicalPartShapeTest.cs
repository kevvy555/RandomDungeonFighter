using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class AnatomicalPartShapeTest
{
    [TestCase(BodyPartType.Torso)]
    [TestCase(BodyPartType.UpperArm)]
    [TestCase(BodyPartType.LowerArm)]
    [TestCase(BodyPartType.UpperLeg)]
    [TestCase(BodyPartType.LowerLeg)]
    [TestCase(BodyPartType.Hand)]
    [TestCase(BodyPartType.Foot)]
    [TestCase(BodyPartType.Finger)]
    [TestCase(BodyPartType.Toe)]
    [TestCase(BodyPartType.Tail)]
    public void ProfilesAreOrderedBoundedAndMatchRayContacts(BodyPartType type)
    {
        var profile=AnatomicalPartShape.For(type)!;
        Assert.That(profile.Rings[0].Axis,Is.EqualTo(-.5f));
        Assert.That(profile.Rings[^1].Axis,Is.EqualTo(.5f));
        Assert.That(profile.Rings.Max(r=>r.Radius),Is.EqualTo(.5f));
        for(var i=0;i<profile.Rings.Count;i++)
        {
            var ring=profile.Rings[i];
            Assert.That(ring.Radius,Is.GreaterThan(0).And.LessThanOrEqualTo(.5f));
            if(i>0)Assert.That(ring.Axis,Is.GreaterThan(profile.Rings[i-1].Axis));
            var origin=profile.AlongDepth?new Vector3(2,0,ring.Axis):new Vector3(2,ring.Axis,0);
            Assert.That(AnatomicalPartShape.IntersectUnit(type,origin,-Vector3.UnitX),
                Is.EqualTo(2-ring.Radius).Within(.0001f));
        }
    }

    [Test]
    public void NarrowWristRejectsEmptyBoxCornerAndCapsHaveFiniteContact()
    {
        Assert.That(AnatomicalPartShape.IntersectUnit(BodyPartType.LowerArm,new(.45f,-.49f,2),-Vector3.UnitZ),Is.Null);
        Assert.That(AnatomicalPartShape.IntersectUnit(BodyPartType.LowerArm,new(0,-2,0),Vector3.UnitY),Is.EqualTo(1.5f).Within(.0001));
        Assert.That(AnatomicalPartShape.IntersectUnit(BodyPartType.LowerArm,Vector3.Zero,Vector3.UnitX),Is.Zero);
        Assert.That(AnatomicalPartShape.IntersectUnit(BodyPartType.LowerArm,new(0,2,0),Vector3.UnitY),Is.Null);
    }
}

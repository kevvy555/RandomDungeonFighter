using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Physical.Body;

[TestFixture]
public sealed class BodyPartHierarchyRulesTest
{
    [Test]
    public void GetParentType_hand_parent_is_lower_arm()
    {
        Assert.That(BodyPartHierarchyRules.GetParentType(BodyPartType.Hand), Is.EqualTo(BodyPartType.LowerArm));
    }

    [Test]
    public void GetChildTypes_torso_includes_head_and_upper_legs()
    {
        var children = BodyPartHierarchyRules.GetChildTypes(BodyPartType.Torso);
        Assert.That(children, Does.Contain(BodyPartType.Head));
        Assert.That(children, Does.Contain(BodyPartType.UpperLeg));
    }

    [Test]
    public void GetParentType_torso_has_no_parent()
    {
        Assert.That(BodyPartHierarchyRules.GetParentType(BodyPartType.Torso), Is.Null);
    }
}

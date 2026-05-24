using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Layout;

[TestFixture]
public sealed class LimbHierarchyRulesTest
{
    [Test]
    public void GetParentType_Hand_ReturnsLowerArm()
    {
        Assert.That(LimbHierarchyRules.GetParentType(BodyPartType.Hand), Is.EqualTo(BodyPartType.LowerArm));
    }

    [Test]
    public void GetParentType_Torso_ReturnsNull()
    {
        Assert.That(LimbHierarchyRules.GetParentType(BodyPartType.Torso), Is.Null);
    }

    [Test]
    public void IsRootPart_OnlyTorso()
    {
        Assert.That(LimbHierarchyRules.IsRootPart(BodyPartType.Torso), Is.True);
        Assert.That(LimbHierarchyRules.IsRootPart(BodyPartType.Head), Is.False);
    }

    [Test]
    public void GetChildTypes_Torso_IncludesHeadAndLimbs()
    {
        var children = LimbHierarchyRules.GetChildTypes(BodyPartType.Torso);
        Assert.That(children, Does.Contain(BodyPartType.Head));
        Assert.That(children, Does.Contain(BodyPartType.UpperArm));
        Assert.That(children, Does.Contain(BodyPartType.UpperLeg));
    }

    [Test]
    public void IsKnownExternalPart_Brain_ReturnsFalse()
    {
        Assert.That(LimbHierarchyRules.IsKnownExternalPart(BodyPartType.Brain), Is.False);
        Assert.That(LimbHierarchyRules.IsKnownExternalPart(BodyPartType.Finger), Is.True);
    }
}

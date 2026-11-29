using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.Godot.UI.Screens;

namespace RandomDungeonFighter.Godot.Tests.Screens;

public sealed class AnatomyViewTest
{
    private static BodyPartComponent Part(BodyPartType type, int side = 0) =>
        new(EntityId.New(), new DefinitionId(type.ToString()), type, .1, .1, .1) { SideIndex = side };

    [Test]
    public void LeftAndRightSelectDistinctCanonicalComponents()
    {
        var left = Part(BodyPartType.Hand);
        var right = Part(BodyPartType.Hand, 1);
        Assert.That(AnatomyView.FindSlot(new[] { left, right }, BodyPartType.Hand, 0), Is.SameAs(left));
        Assert.That(AnatomyView.PartName(right), Is.EqualTo("Right hand"));
        Assert.That(AnatomyView.FindSlot(new[] { left, right }, BodyPartType.Hand, 1), Is.SameAs(right));
    }

    [Test]
    public void UnknownSideAndMissingSlotAreNotFalselyAssigned()
    {
        var part = Part(BodyPartType.Hand);
        part.HasKnownSideIndex = false;
        Assert.That(AnatomyView.FindSlot(new[] { part }, BodyPartType.Hand, 0), Is.Null);
        Assert.That(AnatomyView.PartName(part), Does.Contain("unknown"));
        Assert.That(AnatomyView.FindSlot(new[] { part }, BodyPartType.Foot, 1), Is.Null);
    }

    [Test]
    public void BruiseAndSeveranceUseCanonicalWounds()
    {
        var part = Part(BodyPartType.LowerArm);
        part.BluntDeepWoundCount = 1;
        Assert.That(AnatomyView.Condition(part), Is.EqualTo("Severe bruise"));
        part.IsSevered = true;
        Assert.That(AnatomyView.Condition(part), Is.EqualTo("Severed"));
    }

    [Test]
    public void OrganConditionUsesActualHealthAndNotInventedSide()
    {
        var part = Part(BodyPartType.Lung);
        part.ParentBodyPartId = Guid.NewGuid();
        part.OrganHealth = .5f;
        Assert.That(AnatomyView.Condition(part), Does.Contain("50"));
        Assert.That(AnatomyView.PartName(part), Is.EqualTo("Lung"));
        part.OrganHealth = null;
        Assert.That(AnatomyView.Condition(part), Is.EqualTo("Organ health unavailable"));
    }
}

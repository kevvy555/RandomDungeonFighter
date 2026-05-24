using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class CompactCombatConditionPanelPolicyTest
{
    [Test]
    public void ComputePanelViewportHeight_respects_minimum()
    {
        Assert.That(
            CompactCombatConditionPanelPolicy.ComputePanelViewportHeight(100f),
            Is.EqualTo(CompactCombatConditionPanelPolicy.MinPanelViewportHeightPixels));
    }

    [Test]
    public void ShouldShowArmourSilhouette_only_when_armour_without_wound()
    {
        Assert.That(CompactCombatConditionPanelPolicy.ShouldShowArmourSilhouette(false, true), Is.True);
        Assert.That(CompactCombatConditionPanelPolicy.ShouldShowArmourSilhouette(true, true), Is.False);
    }

    [Test]
    public void ResolveViewModeAfterArmourToggle_clears_wound_when_armour_on()
    {
        var (wound, armour) = CompactCombatConditionPanelPolicy.ResolveViewModeAfterArmourToggle(true);
        Assert.That(wound, Is.False);
        Assert.That(armour, Is.True);
    }
}

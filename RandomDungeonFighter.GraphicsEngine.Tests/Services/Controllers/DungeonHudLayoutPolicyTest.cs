using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Controllers;

[TestFixture]
public sealed class DungeonHudLayoutPolicyTest
{
    [Test]
    public void Completion_constants_match_hud_controller()
    {
        Assert.That(DungeonHudController.CompletionOverlayDuration, Is.EqualTo(DungeonHudLayoutPolicy.CompletionOverlayDuration));
        Assert.That(DungeonHudController.CompletionFadeStart, Is.EqualTo(DungeonHudLayoutPolicy.CompletionFadeStart));
        Assert.That(
            DungeonHudLayoutPolicy.CompletionFadeStartsBeforeOverlayEnds(
                DungeonHudLayoutPolicy.CompletionFadeStart,
                DungeonHudLayoutPolicy.CompletionOverlayDuration),
            Is.True);
    }

    [TestCase(50, 100, 0.5f)]
    [TestCase(0, 100, 0f)]
    [TestCase(10, 0, 0f)]
    public void ComputeStatusBarFillRatio_clamps_zero_max(double current, double max, float expected)
    {
        Assert.That(DungeonHudLayoutPolicy.ComputeStatusBarFillRatio(current, max), Is.EqualTo(expected).Within(0.001f));
    }

    [TestCase(5f, 5f, 2f, 0f)]
    [TestCase(1f, 5f, 2f, 1f)]
    [TestCase(3f, 5f, 2f, 0.6666667f)]
    [TestCase(4f, 5f, 2f, 0.3333333f)]
    public void ComputeCompletionOverlayAlpha_fades_after_fade_start(
        float timer, float duration, float fadeStart, float expectedAlpha)
    {
        Assert.That(
            DungeonHudLayoutPolicy.ComputeCompletionOverlayAlpha(timer, duration, fadeStart),
            Is.EqualTo(expectedAlpha).Within(0.001f));
    }

    [Test]
    public void ComputeFloatingTextScreenY_scales_by_ratio()
    {
        Assert.That(DungeonHudLayoutPolicy.ComputeFloatingTextScreenY(1000f, 0.35f), Is.EqualTo(350f));
    }

    [Test]
    public void ComputeFloatingTextScreenPosition_centers_horizontally()
    {
        var pos = DungeonHudLayoutPolicy.ComputeFloatingTextScreenPosition(800f, 600f, 0.35f);
        Assert.That(pos.X, Is.EqualTo(400f));
        Assert.That(pos.Y, Is.EqualTo(210f));
    }

    [TestCase(3f, 5f, 2f, 1f)]
    [TestCase(1f, 5f, 2f, 0.5f)]
    [TestCase(0f, 5f, 2f, 0f)]
    [TestCase(4f, 5f, 2f, 1f)]
    public void ComputeCompletionOverlayAlphaFromRemainingTimer_fades_near_end(
        float remaining, float duration, float fadeStart, float expected)
    {
        Assert.That(
            DungeonHudLayoutPolicy.ComputeCompletionOverlayAlphaFromRemainingTimer(remaining, duration, fadeStart),
            Is.EqualTo(expected).Within(0.001f));
    }

    [Test]
    public void ComputeScaledTextScreenPosition_centers_scaled_text()
    {
        var pos = DungeonHudLayoutPolicy.ComputeScaledTextScreenPosition(1000, 800, 100f, 20f, 3f);
        Assert.That(pos.X, Is.EqualTo(350f));
        Assert.That(pos.Y, Is.EqualTo(370f));
    }
}

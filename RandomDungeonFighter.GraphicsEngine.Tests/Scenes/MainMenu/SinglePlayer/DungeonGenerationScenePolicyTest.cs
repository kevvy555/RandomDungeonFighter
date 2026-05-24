using Microsoft.Xna.Framework;
using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.SinglePlayer;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes.MainMenu.SinglePlayer;

[TestFixture]
public sealed class DungeonGenerationScenePolicyTest
{
    [Test]
    public void NormalizeSliderBounds_when_min_equals_max_increments_max()
    {
        var (min, max) = DungeonGenerationScenePolicy.NormalizeSliderBounds(5, 5);
        Assert.That(min, Is.EqualTo(5));
        Assert.That(max, Is.EqualTo(6));
    }

    [Test]
    public void ClampPreviewZ_clamps_to_range()
    {
        Assert.That(DungeonGenerationScenePolicy.ClampPreviewZ(0, 2, 8), Is.EqualTo(2));
        Assert.That(DungeonGenerationScenePolicy.ClampPreviewZ(10, 2, 8), Is.EqualTo(8));
        Assert.That(DungeonGenerationScenePolicy.ClampPreviewZ(5, 2, 8), Is.EqualTo(5));
    }

    [Test]
    public void ApplyPreviewZoom_wheel_up_increases_within_bounds()
    {
        var zoom = DungeonGenerationScenePolicy.ApplyPreviewZoom(1f, wheelDelta: 1);
        Assert.That(zoom, Is.EqualTo(1.15f).Within(1e-3));
        Assert.That(zoom, Is.LessThanOrEqualTo(DungeonGenerationScenePolicy.PreviewZoomMax));
    }

    [Test]
    public void ApplyPreviewZoom_wheel_down_decreases()
    {
        var zoom = DungeonGenerationScenePolicy.ApplyPreviewZoom(1f, wheelDelta: -1);
        Assert.That(zoom, Is.EqualTo(1f / 1.15f).Within(1e-3));
    }

    [Test]
    public void ApplyPreviewZoom_zero_delta_returns_unchanged() =>
        Assert.That(DungeonGenerationScenePolicy.ApplyPreviewZoom(2.5f, 0), Is.EqualTo(2.5f));

    [Test]
    public void JunctionTotal_helpers_reflect_valid_total()
    {
        Assert.That(DungeonGenerationScenePolicy.FormatJunctionTotalLabel(100), Is.EqualTo("Total: 100%"));
        Assert.That(DungeonGenerationScenePolicy.IsJunctionTotalValid(100), Is.True);
        Assert.That(DungeonGenerationScenePolicy.IsJunctionTotalValid(99), Is.False);
        Assert.That(DungeonGenerationScenePolicy.ResolveJunctionTotalColor(100), Is.EqualTo(Color.LightGreen));
        Assert.That(DungeonGenerationScenePolicy.ResolveJunctionTotalColor(50), Is.EqualTo(Color.Red));
    }

    [TestCase(null, false)]
    [TestCase("", false)]
    [TestCase("   ", false)]
    [TestCase("My Preset", true)]
    public void IsPresetNameValid_rejects_blank_names(string? name, bool expected) =>
        Assert.That(DungeonGenerationScenePolicy.IsPresetNameValid(name), Is.EqualTo(expected));
}

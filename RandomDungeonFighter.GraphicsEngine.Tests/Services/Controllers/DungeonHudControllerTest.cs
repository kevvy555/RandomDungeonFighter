using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Controllers;

/// <summary>
/// Tests for <see cref="DungeonHudController"/>.
/// Full instantiation requires MonoGame/Nez infrastructure (GPU + content pipeline),
/// so these tests verify constants and static configuration that have game-design significance.
/// </summary>
[TestFixture]
public sealed class DungeonHudControllerTest
{
    [Test]
    public void Completion_overlay_duration_is_five_seconds()
    {
        Assert.That(DungeonHudController.CompletionOverlayDuration, Is.EqualTo(5f));
    }

    [Test]
    public void Completion_fade_start_is_two_seconds()
    {
        Assert.That(DungeonHudController.CompletionFadeStart, Is.EqualTo(2f));
    }

    [Test]
    public void Completion_fade_starts_before_overlay_expires()
    {
        // Fade must begin before the overlay duration ends so there is a visible fade-out period.
        Assert.That(
            DungeonHudController.CompletionFadeStart,
            Is.LessThan(DungeonHudController.CompletionOverlayDuration));
    }

    [Test]
    public void Objectives_panel_top_padding_is_positive()
    {
        Assert.That(DungeonHudController.ObjectivesPanelTopPaddingPx, Is.GreaterThan(0f));
    }

    [Test]
    public void Walk_tuning_panel_bottom_padding_is_positive()
    {
        Assert.That(DungeonHudController.WalkTuningPanelBottomPaddingPx, Is.GreaterThan(0f));
    }
}

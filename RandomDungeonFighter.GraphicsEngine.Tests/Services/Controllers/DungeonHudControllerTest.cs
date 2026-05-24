using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes;
using RandomDungeonFighter.GraphicsEngine.UI;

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
    public void Hud_constants_delegate_to_layout_policy()
    {
        Assert.That(DungeonHudController.CompletionOverlayDuration, Is.EqualTo(DungeonHudLayoutPolicy.CompletionOverlayDuration));
        Assert.That(DungeonHudController.ObjectivesPanelTopPaddingPx, Is.EqualTo(DungeonHudLayoutPolicy.ObjectivesPanelTopPaddingPx));
        Assert.That(DungeonHudLayoutPolicy.CompletionFadeStartsBeforeOverlayEnds(
            DungeonHudController.CompletionFadeStart,
            DungeonHudController.CompletionOverlayDuration), Is.True);
    }

    [Test]
    public void Hud_panel_chrome_content_width_is_positive()
    {
        Assert.That(HudPanelChrome.ContentMinWidth, Is.GreaterThan(0f));
    }

    [Test]
    public void Hud_panel_chrome_outer_width_includes_horizontal_padding()
    {
        Assert.That(
            HudPanelChrome.OuterMinWidth,
            Is.EqualTo(HudPanelChrome.ContentMinWidth + 2f * HudPanelChrome.HorizontalPadding));
    }
}

using RandomDungeonFighter.GraphicsEngine.UI;

namespace RandomDungeonFighter.GraphicsEngine.Tests.UI;

[TestFixture]
public sealed class HudPanelChromeTest
{
    [Test]
    public void OuterMinWidth_includes_horizontal_padding_on_both_sides()
    {
        Assert.That(
            HudPanelChrome.OuterMinWidth,
            Is.EqualTo(HudPanelChrome.ContentMinWidth + 2 * HudPanelChrome.HorizontalPadding).Within(1e-3f));
    }

    [Test]
    public void Background_has_semi_transparent_alpha()
    {
        Assert.That(HudPanelChrome.Background.A, Is.EqualTo(180));
    }
}

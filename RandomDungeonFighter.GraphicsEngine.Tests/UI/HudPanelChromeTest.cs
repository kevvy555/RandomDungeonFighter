using RandomDungeonFighter.GraphicsEngine.UI;

namespace RandomDungeonFighter.GraphicsEngine.Tests.UI;

[TestFixture]
public sealed class HudPanelChromeTest
{
    [Test]
    public void OuterMinWidth_includes_horizontal_padding()
    {
        Assert.That(
            HudPanelChrome.OuterMinWidth,
            Is.EqualTo(HudPanelChrome.ContentMinWidth + 2f * HudPanelChrome.HorizontalPadding));
    }
}

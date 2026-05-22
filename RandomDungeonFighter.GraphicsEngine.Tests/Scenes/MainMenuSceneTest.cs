using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes;

[TestFixture]
public sealed class MainMenuSceneTest
{
    [Test]
    public void Main_menu_button_rows_are_fifty_pixels_tall()
    {
        Assert.That(MainMenuScene.ButtonRowHeightPixels, Is.EqualTo(50f));
    }

    [Test]
    public void Button_row_height_is_positive_for_layout()
    {
        Assert.That(MainMenuScene.ButtonRowHeightPixels, Is.GreaterThan(0f));
    }
}

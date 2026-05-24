using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes;

[TestFixture]
public sealed class SceneBootstrapPolicyTest
{
    [Test]
    public void Main_menu_layout_constants_match_MainMenuScene()
    {
        Assert.That(MainMenuScene.ButtonRowHeightPixels, Is.EqualTo(SceneBootstrapPolicy.MainMenuButtonRowHeightPixels));
        Assert.That(SceneBootstrapPolicy.MainMenuButtonMinWidthPixels, Is.GreaterThan(SceneBootstrapPolicy.MainMenuButtonRowHeightPixels));
    }

    [Test]
    public void Default_menu_font_paths_are_non_empty()
    {
        Assert.That(SceneBootstrapPolicy.DefaultMenuFontPaths, Is.Not.Empty);
        Assert.That(SceneBootstrapPolicy.DefaultMenuFontPaths, Has.All.Not.Empty);
    }

    [TestCase(-1, 3, false)]
    [TestCase(0, 3, true)]
    [TestCase(2, 3, true)]
    [TestCase(3, 3, false)]
    public void IsValidMenuFontIndex_bounds_check(int index, int count, bool expected)
    {
        Assert.That(SceneBootstrapPolicy.IsValidMenuFontIndex(index, count), Is.EqualTo(expected));
    }

    [TestCase(true, true)]
    [TestCase(false, false)]
    public void ShouldShowContinueButton_follows_save_presence(bool hasSave, bool expected)
    {
        Assert.That(SceneBootstrapPolicy.ShouldShowContinueButton(hasSave), Is.EqualTo(expected));
    }

    [TestCase(true, true)]
    [TestCase(false, false)]
    public void ShouldShowArenaButton_when_handler_registered(bool registered, bool expected)
    {
        Assert.That(SceneBootstrapPolicy.ShouldShowArenaButton(registered), Is.EqualTo(expected));
    }
}

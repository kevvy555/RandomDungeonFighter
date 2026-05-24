using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes.MainMenu.Gameplay;

[TestFixture]
public sealed class GameOverScenePolicyTest
{
    [TestCase(Keys.Enter, true)]
    [TestCase(Keys.Escape, true)]
    [TestCase(Keys.Space, false)]
    public void ShouldReturnToMenuOnKey(Keys key, bool expected) =>
        Assert.That(GameOverScenePolicy.ShouldReturnToMenuOnKey(key), Is.EqualTo(expected));

    [Test]
    public void BackgroundColor_IsDarkRedTint()
    {
        Assert.That(GameOverScenePolicy.BackgroundColor.R, Is.EqualTo(20));
        Assert.That(GameOverScenePolicy.BackgroundColor.G, Is.Zero);
    }
}

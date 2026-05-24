using Microsoft.Xna.Framework;
using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes.MainMenu.Gameplay;

[TestFixture]
public sealed class SaveGameScenePolicyTest
{
    [Test]
    public void FormatSaveNotificationText_success_and_failure()
    {
        Assert.That(SaveGameScenePolicy.FormatSaveNotificationText(true), Is.EqualTo("Game Saved!"));
        Assert.That(SaveGameScenePolicy.FormatSaveNotificationText(false), Is.EqualTo("Save Failed!"));
    }

    [Test]
    public void ResolveSaveNotificationColor_matches_outcome()
    {
        Assert.That(SaveGameScenePolicy.ResolveSaveNotificationColor(true), Is.EqualTo(SaveGameScenePolicy.SuccessColor));
        Assert.That(SaveGameScenePolicy.ResolveSaveNotificationColor(false), Is.EqualTo(SaveGameScenePolicy.FailureColor));
    }
}

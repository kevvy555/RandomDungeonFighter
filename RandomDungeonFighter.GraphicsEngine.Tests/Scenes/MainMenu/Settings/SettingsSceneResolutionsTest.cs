using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Settings;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes.MainMenu.Settings;

[TestFixture]
public sealed class SettingsSceneResolutionsTest
{
    [Test]
    public void ResolutionOptions_Includes2560x1340()
    {
        var has = SettingsScene.ResolutionOptions.Any(r => r.W == 2560 && r.H == 1340 && r.Label == "2560x1340");
        Assert.That(has, Is.True);
    }
}

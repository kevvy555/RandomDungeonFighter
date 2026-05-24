using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes.MainMenu.Gameplay;

[TestFixture]
public sealed class DungeonGameSceneBootstrapPolicyTest
{
    [Test]
    public void ShouldSyncCollisionFromBodyParts_true_when_parts_exist()
    {
        Assert.That(DungeonGameSceneBootstrapPolicy.ShouldSyncCollisionFromBodyParts(1), Is.True);
        Assert.That(DungeonGameSceneBootstrapPolicy.ShouldSyncCollisionFromBodyParts(0), Is.False);
    }

    [Test]
    public void Render_layers_keep_hud_above_particles()
    {
        Assert.That(DungeonGameSceneBootstrapPolicy.HudRenderLayer, Is.GreaterThan(DungeonGameSceneBootstrapPolicy.ParticleRenderLayer));
    }
}

using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Generation;

[TestFixture]
public sealed class GenerationControllerTest
{
    [TearDown]
    public void TearDown() => GameSessionStore.Clear();

    [Test]
    public void StartSessionOnCelestialBody_sets_current_session_with_spatial_and_sphere_dig_states()
    {
        var controller = new GenerationController();
        var characterId = EntityId.New();
        const int seed = 42001;

        var config = controller.StartSessionOnCelestialBody(characterId, seed);

        Assert.That(GameSessionStore.Current, Is.Not.Null);
        var session = GameSessionStore.Current!;
        Assert.That(session.CharacterId, Is.EqualTo(characterId));
        Assert.That(session.Config, Is.EqualTo(config));
        Assert.That(session.Spatial, Is.Not.Null);
        Assert.That(session.SphereDigStates.Count, Is.GreaterThan(0));
    }
}

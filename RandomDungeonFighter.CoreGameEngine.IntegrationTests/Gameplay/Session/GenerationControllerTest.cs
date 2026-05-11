using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay.Session;

[TestFixture]
public sealed class GenerationControllerTest
{
    [Test]
    public void BuildGameStartRequest_returns_request_with_config_and_character()
    {
        var controller = new GenerationController();
        var characterId = EntityId.New();
        const int seed = 42001;

        var request = controller.BuildGameStartRequest(characterId, seed);

        Assert.That(request, Is.Not.Null);
        Assert.That(request.CharacterId, Is.EqualTo(characterId));
        Assert.That(request.SessionSeed, Is.EqualTo(seed));
        Assert.That(request.Config, Is.Not.Null);
        Assert.That(request.Config.Seed, Is.EqualTo(seed));
        Assert.That(request.MinPlanetSize, Is.EqualTo(controller.MinPlanetSize));
        Assert.That(request.MaxPlanetSize, Is.EqualTo(controller.MaxPlanetSize));
    }
}

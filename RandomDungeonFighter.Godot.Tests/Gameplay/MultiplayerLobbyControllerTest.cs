using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.Godot.Tests.Gameplay;

public sealed class MultiplayerLobbyControllerTest
{
    [Test]
    public async Task EmptyCharacterStoreCannotHostOrJoin()
    {
        using var manager = new MultiplayerManager();
        var controller = new MultiplayerLobbyController(new EmptyStore(), manager);
        await controller.LoadTask!;
        Assert.That(controller.Characters, Is.Empty);
        Assert.Throws<InvalidOperationException>(() => controller.StartHosting(physical: true));
        Assert.ThrowsAsync<InvalidOperationException>(async () => await controller.JoinGameAsync(Guid.NewGuid(), physical: true));
        Assert.That(manager.IsConnected, Is.False);
    }

    [Test]
    public void PhysicalGenerationConfigPreservesHostPlanetBoundsInWireEncoding()
    {
        var config = new SessionConfig(64, 42, 6) { UseConnectedPhysicalStairs = true,
            PhysicalMinPlanetRadius = 3, PhysicalMaxPlanetRadius = 6 };
        var restored = SessionConfigSerializer.FromJson(SessionConfigSerializer.ToJson(config))!;
        var host = CelestialSystemBlueprint.Create(config, config.PhysicalMinPlanetRadius, config.PhysicalMaxPlanetRadius);
        var client = CelestialSystemBlueprint.Create(restored, restored.PhysicalMinPlanetRadius, restored.PhysicalMaxPlanetRadius);
        Assert.That(client.Bodies.Select(b => (b.DerivedSeed, b.Shape.Radius)),
            Is.EqualTo(host.Bodies.Select(b => (b.DerivedSeed, b.Shape.Radius))));
        Assert.That(restored.UseConnectedPhysicalStairs, Is.True);
    }

    private sealed class EmptyStore : ICharacterStore
    {
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new CharactersDocument());
        public Task SaveAsync(CharactersDocument document, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}

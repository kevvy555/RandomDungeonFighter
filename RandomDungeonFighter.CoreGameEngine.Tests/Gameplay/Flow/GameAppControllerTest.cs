using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Flow;

[TestFixture]
public sealed class GameAppControllerTest
{
    private sealed class InMemoryGameSettingsStore : IGameSettingsStore
    {
        private GameSettings _cached = new();

        public Task<GameSettings> LoadAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_cached);

        public Task SaveAsync(GameSettings settings, CancellationToken cancellationToken = default)
        {
            _cached = settings;
            return Task.CompletedTask;
        }

        public GameSettings GetCached() => _cached;
        public void UpdateCache(GameSettings settings) => _cached = settings;
    }

    [Test]
    public async Task InitializeAsync_loads_settings_into_cache()
    {
        var settingsStore = new InMemoryGameSettingsStore();
        settingsStore.UpdateCache(new GameSettings { MasterVolume = 0.42f });
        var app = new GameAppController(
            new CharacterService(new InMemoryCharacterStore(), new ItemStorageService()),
            settingsStore);

        await app.InitializeAsync();

        Assert.That(app.Flow.State.Screen, Is.EqualTo(GameFlowScreen.MainMenu));
        Assert.That(settingsStore.GetCached().MasterVolume, Is.EqualTo(0.42f).Within(1e-6f));
    }

    [Test]
    public async Task PersistAsync_writes_cached_settings()
    {
        var settingsStore = new InMemoryGameSettingsStore();
        var app = new GameAppController(
            new CharacterService(new InMemoryCharacterStore(), new ItemStorageService()),
            settingsStore);

        settingsStore.UpdateCache(new GameSettings { EffectsVolume = 0.75f });
        await app.PersistAsync();

        var reloaded = await settingsStore.LoadAsync();
        Assert.That(reloaded.EffectsVolume, Is.EqualTo(0.75f).Within(1e-6f));
    }

    [Test]
    public void Flow_exposes_game_flow_controller_instance()
    {
        var app = new GameAppController(
            new CharacterService(new InMemoryCharacterStore(), new ItemStorageService()),
            new InMemoryGameSettingsStore());

        Assert.That(app.Flow, Is.Not.Null);
        Assert.That(app.Flow.State.Screen, Is.EqualTo(GameFlowScreen.MainMenu));
    }
}

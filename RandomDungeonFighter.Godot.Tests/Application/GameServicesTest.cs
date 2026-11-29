using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.Godot.Game.Application;

namespace RandomDungeonFighter.Godot.Tests.Application;

public sealed class GameServicesTest
{
    [Test]
    public async Task InitializeLoadsExistingStoresBeforeApplicationIsReady()
    {
        var stores = new Stores();
        using var services = new GameServices(stores, stores, stores);
        await services.InitializeAsync();
        Assert.That(stores.Calls, Is.EqualTo(new[] { "items", "characters", "settings" }));
        Assert.That(services.Characters.ItemStorage, Is.SameAs(services.Items));
        await services.PersistAsync();
        Assert.That(stores.Calls.Last(), Is.EqualTo("save-settings"));
    }

    [Test]
    public void CancelledStartupDoesNotReadStores()
    {
        var stores = new Stores();
        using var services = new GameServices(stores, stores, stores);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.ThrowsAsync<OperationCanceledException>(
            async () => await services.InitializeAsync(cancellation.Token));
        Assert.That(stores.Calls, Is.Empty);
    }

    private sealed class Stores : ICharacterStore, IItemStore, IGameSettingsStore
    {
        private GameSettings _settings = new();
        public List<string> Calls { get; } = new();

        Task<CharactersDocument> ICharacterStore.GetAsync(CancellationToken cancellationToken)
        {
            Calls.Add("characters");
            return Task.FromResult(new CharactersDocument());
        }

        Task<ItemsDocument> IItemStore.GetAsync(CancellationToken cancellationToken)
        {
            Calls.Add("items");
            return Task.FromResult(new ItemsDocument());
        }

        public Task SaveAsync(CharactersDocument document, CancellationToken cancellationToken)
            => Task.CompletedTask;
        public Task SaveAsync(ItemsDocument document, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task<GameSettings> LoadAsync(CancellationToken cancellationToken)
        {
            Calls.Add("settings");
            return Task.FromResult(_settings);
        }

        public Task SaveAsync(GameSettings settings, CancellationToken cancellationToken)
        {
            Calls.Add("save-settings");
            _settings = settings;
            return Task.CompletedTask;
        }

        public GameSettings GetCached() => _settings;
        public void UpdateCache(GameSettings settings) => _settings = settings;
    }
}

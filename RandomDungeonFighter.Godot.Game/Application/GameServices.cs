using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.DAL.Storage;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Application-owned composition of existing Core services and storage contracts.</summary>
public sealed class GameServices : IDisposable
{
    public GameServices(ICharacterStore characters, IItemStore items, IGameSettingsStore settings)
    {
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        Items = new ItemStorageService(items ?? throw new ArgumentNullException(nameof(items)));
        Characters = new CharacterService(characters ?? throw new ArgumentNullException(nameof(characters)), Items);
        App = new GameAppController(Characters, Settings);
        Multiplayer = new MultiplayerManager();
        Session = new SessionBinding(Characters, Multiplayer);
    }

    public IGameSettingsStore Settings { get; }
    public ItemStorageService Items { get; }
    public CharacterService Characters { get; }
    public GameAppController App { get; }
    public MultiplayerManager Multiplayer { get; }
    public SessionBinding Session { get; }

    public static GameServices CreateDesktop()
    {
        var storage = new DesktopStorageClient();
        return new GameServices(new LocalCharacterStore(storage), new LocalItemStore(storage),
            new LocalGameSettingsStore(storage));
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Items.LoadAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await Characters.RestoreCurrentCharacterAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await App.InitializeAsync(cancellationToken);
    }

    public Task PersistAsync(CancellationToken cancellationToken = default)
        => App.PersistAsync(cancellationToken);

    public void Dispose()
    {
        Session.Suspend();
        Multiplayer.Dispose();
    }
}

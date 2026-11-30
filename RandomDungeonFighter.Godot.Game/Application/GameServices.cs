using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.DAL.Storage;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Application-owned composition of existing Core services and storage contracts.</summary>
public sealed class GameServices : IDisposable
{
    public GameServices(ICharacterStore characters, IItemStore items, IGameSettingsStore settings,
        GameDataCatalog? catalog = null, DesktopStorageClient? storage = null)
    {
        Catalog = catalog;
        Storage = storage;
        Crafting = new CraftingServices();
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        Items = new ItemStorageService(items ?? throw new ArgumentNullException(nameof(items)));
        CharacterStore = characters ?? throw new ArgumentNullException(nameof(characters));
        Characters = new CharacterService(CharacterStore, Items, catalog is null?null:
            id=>catalog.Definitions.GetAllMaterials().FirstOrDefault(m=>m.Id==id)?.BaseProps.Density??0);
        if (catalog is not null)
            CharacterSelection = new CharacterSelectionController(characters, Characters, catalog.Definitions, catalog.Species);
        App = new GameAppController(Characters, Settings);
        Multiplayer = new MultiplayerManager();
        Session = new SessionBinding(Characters, Multiplayer, new InjuryEffectService(), catalog?.InjuryDefinitions);
    }

    public GameDataCatalog? Catalog { get; }
    private ICharacterStore CharacterStore { get; }
    public DesktopStorageClient? Storage { get; }
    public CraftingServices Crafting { get; }
    public GameTimeService? Clock { get; private set; }
    public PhysicalSessionFrame? PhysicalFrame { get; private set; }
    public GameSaveService? SaveGame { get; private set; }
    public IGameSettingsStore Settings { get; }
    public ItemStorageService Items { get; }
    public CharacterService Characters { get; }
    public CharacterSelectionController? CharacterSelection { get; }
    public GameAppController App { get; }
    public MultiplayerManager Multiplayer { get; }
    public SessionBinding Session { get; }

    public static GameServices CreateDesktop()
    {
        PackagedGameResources.RequireSounds(Path.Combine(AppContext.BaseDirectory,"Sounds"));
        var storage = new DesktopStorageClient(failOnReadError: true);
        var catalog = GameDataCatalog.Open(storage.AppDataPath, Path.Combine(AppContext.BaseDirectory, "Data"));
        return new GameServices(new LocalCharacterStore(storage), new LocalItemStore(storage),
            new LocalGameSettingsStore(storage), catalog, storage);
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Items.LoadAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await Characters.RestoreCurrentCharacterAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await App.InitializeAsync(cancellationToken);
        var settings = Settings.GetCached();
        Clock = new GameTimeService(settings.GameTimeSettings);
        var population = Catalog is { } catalog
            ? new PhysicalDungeonPopulation(catalog.Species, catalog.Definitions, Items, new EquipService()) : null;
        PhysicalCombatSession? physicalCombat=null;
        if(Catalog is { } data)
        {
            var equip=new EquipService();
            var pipeline=new DamagePipelineService(new HitLocationService(),new WoundService(),new InjuryEffectService(),
                data.InjuryDefinitions,new CriticalInjuryService(new DeathTimerService()),data.SpeciesDefinitions,new DamageReportPool(),Items);
            var combat=new CombatService(pipeline,new CombatOutcomeProcessor(new SeveranceService(equip),equip),
                durabilityService:new DurabilityService(Crafting.MaterialAggregation),defs:data.Definitions,itemStorage:Items);
            physicalCombat=new(data.Definitions,Crafting.Derived,data.SpeciesDefinitions,Items,combat);
        }
        PhysicalFrame = new PhysicalSessionFrame(Clock, settings, Characters, Crafting.Derived, Catalog?.Definitions, population,physicalCombat);
        SaveGame = new GameSaveService(Characters, Catalog?.Storage, Catalog?.Document,
            saveSaveGame: Storage is { } storage ? storage.SaveSaveGameAsync : null,
            gameTimeService: Clock,
            saveSessionDocument: Storage is { } sessionStorage ? sessionStorage.SaveSessionSaveAsync : null,
            saveWorldDocument: Storage is { } worldStorage ? worldStorage.SaveWorldSaveAsync : null);
    }

    public MultiplayerLobbyController CreateLobby(RandomDungeonFighter.CoreGameEngine.Items.Common.EntityId? initialCharacter = null)
        => new(CharacterStore, Multiplayer, initialCharacter);

    public Task PersistAsync(CancellationToken cancellationToken = default)
        => App.PersistAsync(cancellationToken);

    public void Dispose()
    {
        Session.Suspend();
        Multiplayer.Dispose();
    }
}

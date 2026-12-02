using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Composition/lifetime of a temporary fight. All items, characters,
/// clock and world state are isolated from the campaign and its backing stores.</summary>
public sealed class ArenaRuntime : IDisposable
{
    private readonly MultiplayerManager _network;
    private readonly CombatLogger _logger;
    private readonly string _logDirectory;
    private bool _disposed,_logAttempted;
    public ItemStorageService Items {get;}
    public Character Player {get;}
    public GameSessionController Controller {get;}
    public PhysicalWorldBinding World {get;}
    public PhysicalSessionFrame Frame {get;}
    public ArenaFightLifecycle Fight {get;}
    public string? LogPath {get;private set;}
    public string? LogError {get;private set;}
    public int HitCount=>_logger.EntryCount;

    public ArenaRuntime(ArenaConfig config,GameDataCatalog catalog,CraftingServices crafting,GameSettings settings,string? logDirectory=null,PhysicalAnatomyCalibration? calibration=null)
    {
        _logDirectory=logDirectory??CombatLogger.DefaultOutputDirectory;
        Items=new ItemStorageService();
        var factory=new ArenaCharacterFactory(catalog.Species,catalog.Definitions,Items,new EquipService());
        Player=factory.CreatePlayer(config,EntityId.New());
        if(Player.MainHandItemId is null)
            throw new InvalidOperationException("Selected arena weapon could not be created from registered definitions.");
        var center=ArenaSessionBuilder.GetRoomCenter(config.RoomSize);
        var opponents=factory.CreateMonsters(config,center.X,center.Y,ArenaSessionBuilder.GetRoomRadius(config.RoomSize));
        if(config.MonsterWeaponMode==ArenaWeaponMode.Specific&&opponents.Any(m=>m.MainHandItemId is null))
            throw new InvalidOperationException("Selected opponent weapon could not be created or equipped.");
        var session=PhysicalArenaBuilder.Build(config,Player.Id,opponents,calibration?.StandingShape(Player),
            calibration is null?null:calibration.StandingShape,calibration);
        Fight=new(config,Player,opponents);
        var characters=new CharacterService(new TemporaryCharacterStore(),Items);
        characters.SetCurrentCharacterLocal(Player);
        var clock=new GameTimeService(settings.GameTimeSettings);
        var combat=PhysicalCombatComposition.Create(catalog,crafting,Items,config.Seed,calibration);
        Frame=new PhysicalSessionFrame(clock,settings,characters,crafting.Derived,catalog.Definitions,combat:combat.Session);
        _logger=new CombatLogger(combat.Service);
        _network=new MultiplayerManager();
        try
        {
            Controller=new GameSessionController(session,_network,characters,new InjuryEffectService(),catalog.InjuryDefinitions,calibration);
            Controller.RestoreSnapshot(session.LastControllerSnapshot!);
            World=new PhysicalWorldBinding(Controller);
            Frame.AttachSession(session);
            _logger.Start();
        }
        catch
        {
            World?.Dispose();
            _network.Dispose();
            throw;
        }
    }

    public void Advance(InputState input,float seconds)
    {
        if(Fight.Outcome is not null)return;
        Frame.Advance(Controller,input,0,seconds);
        if(Fight.Evaluate() is not null)Finish();
    }

    public void Abandon()
    {
        Fight.Abandon();Finish();
    }

    private void Finish()
    {
        Controller.IsPlaying=false;
        _logger.Stop();
        if(_logAttempted)return;
        _logAttempted=true;
        try
        {
            var path=Path.Combine(_logDirectory,
                Path.GetFileNameWithoutExtension(CombatLogger.GenerateFileName(Fight.Config.Seed))+"_"+Guid.NewGuid().ToString("N")+".json");
            _logger.ExportJson(Fight.Config,Fight.Outcome!,path);
            LogPath=path;
        }
        catch(Exception error)
        {
            LogError=error.Message;
            RandomDungeonFighter.CoreGameEngine.Debugging.DebugLog.Log("Arena log export failed",
                RandomDungeonFighter.CoreGameEngine.Debugging.DebugLogSeverity.Error,error);
        }
    }

    public void Dispose()
    {
        if(_disposed)return;
        if(Fight.Outcome is null)Abandon();
        _logger.Stop();World.Dispose();_network.Dispose();_disposed=true;
    }

    private sealed class TemporaryCharacterStore:ICharacterStore
    {
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken=default)
            =>Task.FromResult(new CharactersDocument());
        public Task SaveAsync(CharactersDocument doc,CancellationToken cancellationToken=default)
            =>throw new InvalidOperationException("Arena characters cannot be persisted.");
    }
}

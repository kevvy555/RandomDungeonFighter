using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.DAL.Storage;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Physical resume reads a single committed generation, never independently
/// changing profile/item files. Legacy files are preserved, not converted (D17).</summary>
public sealed class PhysicalSaveBinding(DesktopStorageClient storage, GameSaveService saves,
    SessionBinding sessionBinding, CharacterService characters,PhysicalSessionFrame? frame=null)
{
    private readonly SemaphoreSlim _gate=new(1,1);
    private Guid? _validatedGeneration;
    public bool HasSave => storage.PhysicalSaveExists()||storage.SplitSaveGameExists()||storage.HasIncompleteSplitSave()||storage.SaveGameExists();

    public async Task<SaveResult> SaveAsync(CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            var session=GameSessionStore.Current??throw new InvalidOperationException("No active session.");
            sessionBinding.Controller?.SaveSnapshot();
            var player=characters.CurrentCharacter??throw new InvalidOperationException("No active character.");
            frame?.CaptureRuntime(session);
            var doc=PhysicalSaveMapper.Capture(session,player,characters.ItemStorage.GetAll(),saves.TotalGameSeconds);
            if(storage.PhysicalSaveExists())
            {
                var previous=await storage.LoadPhysicalSaveAsync(token)??throw new InvalidDataException("Missing committed generation.");
                if(_validatedGeneration!=previous.GenerationId)
                    await Task.Run(()=>PhysicalSaveMapper.Restore(previous),token);
            }
            var result=await saves.SaveAllAsync(null,token);
            if(!result.Success)return result;
            token.ThrowIfCancellationRequested();
            await storage.SavePhysicalAsync(doc,token);
            _validatedGeneration=doc.GenerationId;
            result.SessionSaved=true;
            return result;
        }
        finally{_gate.Release();}
    }

    /// <summary>Commit terminal profile progress without overwriting the previous world generation.</summary>
    public async Task<SaveResult> PersistDeathAsync(CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            if (characters.CurrentCharacter is not { IsDead: true })
                throw new InvalidOperationException("No dead campaign character to persist.");
            return await saves.SaveAllAsync(null, token);
        }
        finally { _gate.Release(); }
    }

    public async Task<GameSession> LoadAsync(CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            var doc=await storage.LoadPhysicalSaveAsync(token)
                ??throw new InvalidDataException("No committed physical save. Earlier save files have been preserved.");
            var restored=await Task.Run(()=>PhysicalSaveMapper.Restore(doc),token);
            var profiles=await characters.GetAllAsync(token);
            if (!profiles.Any(p => p.Id == restored.Character.Id))
                throw new InvalidDataException("The saved character profile no longer exists. The world save is preserved but cannot be resumed.");
            if (profiles.Any(p => p.Id == restored.Character.Id && p.IsDead) ||
                characters.CurrentCharacter is { IsDead: true } current && current.Id == restored.Character.Id)
                throw new InvalidDataException("This character has died. The earlier world save is preserved but cannot be resumed.");
            // Reject incompatible scale before replacing the selected character,
            // inventory or clock. The original save stays intact.
            var calibration=sessionBinding.AnatomyCalibration;
            var session=restored.Session;
            var world=new WorldVolumeQueries(session.Config.SegmentSizeTiles,session.CreateVolume);
            PhysicalCalibrationTransition.Prepare(session,world,session.LastControllerSnapshot?.Physical,
                calibration,calibration?.StandingShape(restored.Character).Anatomy);
            var others=profiles.Where(p=>p.Id!=restored.Character.Id).Select(p=>p.Id).ToHashSet();
            token.ThrowIfCancellationRequested();
            characters.ItemStorage.RestorePhysicalItems(restored.Items,others);
            characters.SetCurrentCharacterLocal(restored.Character);
            saves.RestoreGameTime(doc.Session);
            _validatedGeneration=doc.GenerationId;
            return restored.Session;
        }
        finally{_gate.Release();}
    }
}

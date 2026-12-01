using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Adapts the existing session and controller lifecycle for the Godot host.</summary>
public sealed class SessionBinding(CharacterService characters, MultiplayerManager multiplayer,
    InjuryEffectService? defaultInjuryEffects = null,
    IInjuryEffectDefinitionService? defaultInjuryDefinitions = null,PhysicalAnatomyCalibration? calibration=null)
{
    public PhysicalAnatomyCalibration? AnatomyCalibration=>calibration;
    public GameSessionController? Controller { get; private set; }
    public PhysicalWorldBinding? PhysicalWorld { get; private set; }

    public SessionConfig StartCelestialSession(GenerationController generation, EntityId characterId, int seed, bool startInDungeon = false)
    {
        ArgumentNullException.ThrowIfNull(generation);
        Suspend();
        return generation.StartSessionOnCelestialBody(characterId, seed, connectedPhysicalStairs: true, startInDungeon: startInDungeon);
    }

    public GameSessionController AttachCurrent(
        InjuryEffectService? injuryEffects = null,
        IInjuryEffectDefinitionService? injuryDefinitions = null)
    {
        var session = GameSessionStore.Current
            ?? throw new InvalidOperationException("No active dungeon session.");
        if (!session.IsPhysicalOnly)
            throw new NotSupportedException("Godot requires a new continuous physical session.");
        if (Controller is { } existing && ReferenceEquals(existing.Session, session))
            return existing;

        Suspend();
        var controller = new GameSessionController(session, multiplayer, characters,
            injuryEffects ?? defaultInjuryEffects, injuryDefinitions ?? defaultInjuryDefinitions,calibration);
        if (session.LastControllerSnapshot is { } snapshot)
        {
            controller.RestoreSnapshot(snapshot);
        }

        // Godot never attaches the retained legacy planar simulation.
        PhysicalWorld = new PhysicalWorldBinding(controller);
        Controller = controller;
        session.LastControllerSnapshot = null;
        return controller;
    }

    /// <summary>Reload persisted character/equipment before initial entry, as the legacy host does.</summary>
    public async Task<bool> ReloadCharacterAsync(EntityId characterId, CancellationToken cancellationToken = default)
    {
        await characters.ItemStorage.LoadAsync(cancellationToken);
        var all = await characters.GetAllAsync(cancellationToken);
        var character = all.FirstOrDefault(candidate => candidate.Id == characterId);
        if (character is null)
            return false;

        characters.SetCurrentCharacterLocal(character);
        return true;
    }

    public void Suspend()
    {
        Controller?.SaveSnapshot();
        PhysicalWorld?.Dispose();
        PhysicalWorld = null;
        Controller = null;
    }
}

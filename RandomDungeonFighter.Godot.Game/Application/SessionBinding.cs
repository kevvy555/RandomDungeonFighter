using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Adapts the existing session and controller lifecycle for the Godot host.</summary>
public sealed class SessionBinding(CharacterService characters, MultiplayerManager multiplayer)
{
    public GameSessionController? Controller { get; private set; }

    public SessionConfig StartCelestialSession(GenerationController generation, EntityId characterId, int seed)
    {
        ArgumentNullException.ThrowIfNull(generation);
        Suspend();
        return generation.StartSessionOnCelestialBody(characterId, seed);
    }

    public GameSessionController AttachCurrent(
        InjuryEffectService? injuryEffects = null,
        IInjuryEffectDefinitionService? injuryDefinitions = null)
    {
        var session = GameSessionStore.Current
            ?? throw new InvalidOperationException("No active dungeon session.");
        if (Controller is { } existing && ReferenceEquals(existing.Session, session))
            return existing;

        Suspend();
        var controller = new GameSessionController(session, multiplayer, characters,
            injuryEffects, injuryDefinitions);
        if (session.LastControllerSnapshot is { } snapshot)
        {
            controller.RestoreSnapshot(snapshot);
            session.LastControllerSnapshot = null;
        }

        Controller = controller;
        return controller;
    }

    public void Suspend()
    {
        Controller?.SaveSnapshot();
        Controller = null;
    }
}

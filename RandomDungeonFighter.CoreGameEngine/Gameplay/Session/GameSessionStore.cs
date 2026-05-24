using System;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

public static class GameSessionStore
{
    public static GameSession? Current { get; set; }

    /// <summary>
    /// Optional hook registered by the active gameplay scene to copy live controller and
    /// world runtime state into <see cref="GameSession"/> immediately before serialization.
    /// </summary>
    public static Action<GameSession>? PreSaveCapture { get; set; }

    public static void Clear() => Current = null;

    public static void ClearPreSaveCapture() => PreSaveCapture = null;
}

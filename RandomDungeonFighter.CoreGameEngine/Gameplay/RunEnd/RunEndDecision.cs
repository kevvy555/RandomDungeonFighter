using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;

public sealed record RunEndDecision(
    bool InterceptDefaultFlow,
    bool PersistCurrentCharacter,
    bool ShowArenaOverlay,
    bool NavigateToGameOver,
    string OutcomeCode = "");
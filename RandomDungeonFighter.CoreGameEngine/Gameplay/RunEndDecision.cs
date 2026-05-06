namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed record RunEndDecision(
    bool InterceptDefaultFlow,
    bool PersistCurrentCharacter,
    bool ShowArenaOverlay,
    bool NavigateToGameOver,
    string OutcomeCode = "");
namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed class ArenaRunEndPolicy : IRunEndPolicy
{
    public GameRunMode Mode => GameRunMode.Arena;

    public RunEndDecision Resolve(RunEndTrigger trigger)
    {
        return trigger switch
        {
            RunEndTrigger.PlayerDefeated => new RunEndDecision(
                InterceptDefaultFlow: true,
                PersistCurrentCharacter: true,
                ShowArenaOverlay: true,
                NavigateToGameOver: false,
                OutcomeCode: "DEFEAT"),
            RunEndTrigger.AllMonstersDefeated => new RunEndDecision(
                InterceptDefaultFlow: true,
                PersistCurrentCharacter: true,
                ShowArenaOverlay: true,
                NavigateToGameOver: false,
                OutcomeCode: "VICTORY"),
            RunEndTrigger.FightAbandoned => new RunEndDecision(
                InterceptDefaultFlow: true,
                PersistCurrentCharacter: false,
                ShowArenaOverlay: true,
                NavigateToGameOver: false,
                OutcomeCode: "ABANDONED"),
            _ => new RunEndDecision(
                InterceptDefaultFlow: false,
                PersistCurrentCharacter: false,
                ShowArenaOverlay: false,
                NavigateToGameOver: false)
        };
    }
}
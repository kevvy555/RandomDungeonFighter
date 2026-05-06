namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed class CampaignRunEndPolicy : IRunEndPolicy
{
    public GameRunMode Mode => GameRunMode.Campaign;

    public RunEndDecision Resolve(RunEndTrigger trigger)
    {
        return trigger == RunEndTrigger.PlayerDefeated
            ? new RunEndDecision(
                InterceptDefaultFlow: true,
                PersistCurrentCharacter: true,
                ShowArenaOverlay: false,
                NavigateToGameOver: true)
            : new RunEndDecision(
                InterceptDefaultFlow: false,
                PersistCurrentCharacter: false,
                ShowArenaOverlay: false,
                NavigateToGameOver: false);
    }
}
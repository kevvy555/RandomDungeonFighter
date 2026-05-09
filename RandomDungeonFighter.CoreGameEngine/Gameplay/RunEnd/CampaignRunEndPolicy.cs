using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;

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
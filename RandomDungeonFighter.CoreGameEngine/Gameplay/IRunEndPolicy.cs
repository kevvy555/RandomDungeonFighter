namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public interface IRunEndPolicy
{
    GameRunMode Mode { get; }
    RunEndDecision Resolve(RunEndTrigger trigger);
}
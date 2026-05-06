namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public interface IRunEndPolicyResolver
{
    IRunEndPolicy Resolve(GameRunMode runMode);
}
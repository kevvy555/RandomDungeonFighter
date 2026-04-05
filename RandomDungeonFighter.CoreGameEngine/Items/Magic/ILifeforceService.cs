using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Magic
{
    public interface ILifeforceService
    {
        LifeforceDrainResult Drain(ICreatureStats character, double amount);
        LifeforceRegenResult Regenerate(ICreatureStats character, double deltaSeconds);
    }
}

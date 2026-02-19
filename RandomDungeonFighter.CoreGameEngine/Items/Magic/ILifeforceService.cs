using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Magic
{
    public interface ILifeforceService
    {
        LifeforceDrainResult Drain(CharacterInstance character, double amount);
        LifeforceRegenResult Regenerate(CharacterInstance character, double deltaSeconds);
    }
}

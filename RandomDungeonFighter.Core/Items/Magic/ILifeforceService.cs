using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Magic
{
    public interface ILifeforceService
    {
        LifeforceDrainResult Drain(CharacterInstance character, double amount);
        LifeforceRegenResult Regenerate(CharacterInstance character, double deltaSeconds);
    }
}

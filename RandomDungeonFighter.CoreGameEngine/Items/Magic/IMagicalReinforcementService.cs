using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Magic
{
    public interface IMagicalReinforcementService
    {
        ReinforcementDecision ReinforceJointIfNeeded(
            ItemInstance item,
            ConnectionInstance joint,
            double stressTotalOnJoint,
            double physicalTolerance,
            CharacterInstance wielder,
            IDefinitionStore defs);
    }
}

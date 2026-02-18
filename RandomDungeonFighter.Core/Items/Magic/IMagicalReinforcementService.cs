using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Magic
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

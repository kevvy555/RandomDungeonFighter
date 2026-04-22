using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Magic
{
    public interface IMagicalReinforcementService
    {
        ReinforcementDecision ReinforceJointIfNeeded(
            ItemInstance item,
            ConnectionInstance joint,
            double stressTotalOnJoint,
            double physicalTolerance,
            ICreatureStats wielder,
            IDefinitionStore defs);
    }
}

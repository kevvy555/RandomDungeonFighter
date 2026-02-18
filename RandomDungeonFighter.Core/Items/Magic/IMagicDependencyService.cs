using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Magic
{
    public interface IMagicDependencyService
    {
        /// <summary>
        /// Marks a joint magic-dependent when physical tolerance is insufficient but reinforcement made it succeed.
        /// </summary>
        void MarkMagicDependentJoint(ItemInstance item, ConnectionInstance joint, bool isMagicDependent);

        /// <summary>
        /// Clears magic dependency info for joints no longer present.
        /// </summary>
        void Cleanup(ItemInstance item);
    }
}

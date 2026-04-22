using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;

namespace RandomDungeonFighter.CoreGameEngine.Items.Magic
{
    public sealed class MagicDependencyService : IMagicDependencyService
    {
        public void MarkMagicDependentJoint(ItemInstance item, ConnectionInstance joint, bool isMagicDependent)
        {
            var key = ConnectionKey.Of(joint);

            if (isMagicDependent)
                item.MagicState.MagicDependentJoints.Add(key);
            else
                item.MagicState.MagicDependentJoints.Remove(key);

            item.MagicState.IsMagicDependent = item.MagicState.MagicDependentJoints.Count > 0;
        }

        public void Cleanup(ItemInstance item)
        {
            var existing = item.Connections.Select(ConnectionKey.Of).ToHashSet();
            var keys = item.MagicState.MagicDependentJoints.ToList();
            foreach (var k in keys)
            {
                if (!existing.Contains(k))
                    item.MagicState.MagicDependentJoints.Remove(k);
            }

            item.MagicState.IsMagicDependent = item.MagicState.MagicDependentJoints.Count > 0;
        }
    }
}

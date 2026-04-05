using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Utilities
{
    public static class DeterministicOrdering
    {
        public static IEnumerable<ItemPartComponent> PartsById(ItemInstance item)
            => item.Parts.Values.OrderBy(p => p.PartId.Value);

        public static IEnumerable<ConnectionInstance> ConnectionsByKey(ItemInstance item)
            => item.Connections
                .OrderBy(c => c.ParentPartId.Value)
                .ThenBy(c => c.ChildPartId.Value)
                .ThenBy(c => c.AnchorKind)
                .ThenBy(c => c.AnchorSlotId ?? string.Empty, StringComparer.Ordinal);
    }
}

using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Simulation
{
    public static class StatusEffectMaintenance
    {
        /// <summary>
        /// Prunes status effects whose source item is no longer present/active.
        /// Caller provides active item ids (e.g. equipped items).
        /// </summary>
        public static IReadOnlyList<StatusEffectInstance> PruneByActiveSources(
            IEnumerable<StatusEffectInstance> activeStatuses,
            IEnumerable<EntityId> activeSourceItemIds)
        {
            var active = activeSourceItemIds.ToHashSet();
            return activeStatuses.Where(s => active.Contains(s.SourceItemId)).ToList();
        }
    }
}

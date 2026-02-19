using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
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

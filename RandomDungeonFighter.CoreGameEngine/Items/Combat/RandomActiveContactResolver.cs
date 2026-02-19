using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    /// <summary>
    /// "Random" contact selection driven by caller-provided roll (deterministic given same roll+state).
    /// </summary>
    public sealed class RandomActiveContactResolver : IImpactResolver
    {
        public EntityId SelectActiveContactPart(ItemInstance item, IDefinitionStore defs, int roll)
        {
            var candidates = GetContactCandidates(item, defs);
            if (candidates.Count == 0)
                return item.RootPartId;

            var idx = Mod(roll, candidates.Count);
            return candidates[idx];
        }

        public IReadOnlyList<EntityId> GetContactCandidates(ItemInstance item, IDefinitionStore defs)
        {
            // Prefer "edge" / "contact" type parts by heuristic on definition id (until explicit tags exist).
            var ordered = item.Parts.Values.OrderBy(p => p.PartId.Value).ToList();

            static bool IsEdge(string id) =>
                id.Contains("blade", StringComparison.OrdinalIgnoreCase) ||
                id.Contains("point", StringComparison.OrdinalIgnoreCase) ||
                id.Contains("edge", StringComparison.OrdinalIgnoreCase) ||
                id.Contains("head", StringComparison.OrdinalIgnoreCase);

            var edges = ordered.Where(p => IsEdge(p.DefinitionId.Value)).ToList();
            return edges.Count > 0 ? edges.Select(p => p.PartId).ToList() : ordered.Select(p => p.PartId).ToList();
        }

        private static int Mod(int a, int b) => ((a % b) + b) % b;
    }
}

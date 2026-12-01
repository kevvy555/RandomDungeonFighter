using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Combat
{
    /// <summary>
    /// Selects the striking contact part of a weapon using normalised <see cref="PartDef.ContactWeight"/>.
    /// Augment parts (category <see cref="PartCategory.Augment"/>) are excluded from selection;
    /// they never participate as a striking surface.
    /// </summary>
    public sealed class CombatContactPartSelector : IImpactResolver
    {
        /// <summary>
        /// Deterministically selects a contact part given an external roll (0-based integer).
        /// The roll is mapped into the normalised weight distribution. Deterministic for the same
        /// roll + weapon state.
        /// </summary>
        public EntityId SelectContactPart(ItemInstance item, IDefinitionStore defs, int roll)
        {
            var candidates = BuildWeightedCandidates(item, defs);
            if (candidates.Count == 0)
                return item.RootPartId;

            var totalWeight = 0.0;
            foreach (var (_, weight) in candidates)
                totalWeight += weight;

            if (totalWeight <= 0.0)
                return candidates[0].PartId;

            // Map roll to a 0..1 position within the weight distribution.
            // Use absolute value and modulo to keep deterministic for any roll value.
            var position = (Math.Abs(roll) % 10000) / 10000.0 * totalWeight;

            var cumulative = 0.0;
            foreach (var (partId, weight) in candidates)
            {
                cumulative += weight;
                if (position < cumulative)
                    return partId;
            }

            return candidates[candidates.Count - 1].PartId;
        }

        /// <inheritdoc />
        public EntityId SelectActiveContactPart(ItemInstance item, IDefinitionStore defs, int roll)
            => SelectContactPart(item, defs, roll);

        /// <summary>
        /// Returns all non-augment parts ordered by <see cref="PartDef.ContactWeight"/> descending,
        /// for UI/debug display.
        /// </summary>
        public IReadOnlyList<EntityId> GetContactCandidates(ItemInstance item, IDefinitionStore defs)
        {
            return BuildWeightedCandidates(item, defs)
                .OrderByDescending(c => c.Weight)
                .Select(c => c.PartId)
                .ToList();
        }

        /// <summary>Actual physical contact must be an intact, defined non-augment part.
        /// The legacy random selector retains its existing behavior.</summary>
        public static bool IsPhysicalContactPart(ItemInstance item,IDefinitionStore defs,EntityId id)
            =>item.Parts.TryGetValue(id,out var part)&&part.Durability.Current01>0&&
                defs.TryGetPart(part.DefinitionId,out var definition)&&definition.Category!=PartCategory.Augment;

        private static List<(EntityId PartId, double Weight)> BuildWeightedCandidates(
            ItemInstance item, IDefinitionStore defs)
        {
            var result = new List<(EntityId, double)>();

            foreach (var part in item.Parts.Values.OrderBy(p => p.PartId.Value))
            {
                if (!defs.TryGetPart(part.DefinitionId, out var partDef))
                    continue;

                // Augments never participate in contact selection.
                if (partDef.Category == PartCategory.Augment)
                    continue;

                result.Add((part.PartId, partDef.ContactWeight));
            }

            return result;
        }
    }
}

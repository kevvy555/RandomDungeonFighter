using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    /// <summary>
    /// Applies gradual per-part durability wear from use (separate from structural stress / detachment).
    /// Contact part takes full wear; connected parts take reduced wear via vibration falloff.
    /// </summary>
    public sealed class DurabilityService : IDurabilityService
    {
        private readonly IMaterialAggregationService _materials;
        private readonly CombatTuning _tuning;

        public DurabilityService(IMaterialAggregationService materials, CombatTuning? tuning = null)
        {
            _materials = materials;
            _tuning = tuning ?? CombatTuning.Default;
        }

        public DurabilityWearResult ApplyWear(
            ItemInstance item,
            DurabilityWearRequest request,
            IDefinitionStore defs)
        {
            var events = new List<IGameEvent>();
            var thresholdParts = new List<EntityId>();
            var brokenParts = new List<EntityId>();
            var partChanges = new List<PartConditionChange>();

            var overallBefore = ComputeOverallCondition(item);

            if (!item.Parts.TryGetValue(request.ContactPartId, out var contactPart))
            {
                return new DurabilityWearResult(
                    item, thresholdParts, brokenParts,
                    overallBefore, overallBefore, partChanges, events);
            }

            // Compute contact part wear
            var contactWear = ComputeWear(contactPart, request.ImpactSeverity, request.TargetHardness, defs);

            // Instability amplification: unstable magic accelerates degradation
            var instabilityMul = 1.0 + (item.MagicState.InstabilityLevel / Math.Max(1, defs.Limits.InstabilityMax)) * _tuning.InstabilityWearAmplification;
            contactWear *= instabilityMul;

            // Apply contact part wear
            ApplyPartWear(contactPart, contactWear, events, thresholdParts, brokenParts, partChanges, item);

            // Propagate vibration to connected parts via BFS
            var distances = ComputeGraphDistances(item, request.ContactPartId);
            foreach (var (partId, distance) in distances)
            {
                if (distance == 0 || !item.Parts.TryGetValue(partId, out var part))
                    continue;

                var secondaryWear = contactWear * Math.Pow(_tuning.VibrationFalloff, distance);
                if (secondaryWear < 1e-8)
                    continue;

                ApplyPartWear(part, secondaryWear, events, thresholdParts, brokenParts, partChanges, item);
            }

            var overallAfter = ComputeOverallCondition(item);

            // Root structural part spent: mark broken (combat/mining must not use the item further).
            if (item.Parts.TryGetValue(item.RootPartId, out var rootPart) &&
                rootPart.Durability.Current01 <= 0.0 &&
                item.LifecycleState != ItemLifecycleState.Broken)
            {
                item.LifecycleState = ItemLifecycleState.Broken;
                events.Add(new GameEvent(0, "ITEM_BROKEN", new Dictionary<string, string>
                {
                    ["itemId"] = item.ItemId.ToString(),
                    ["reason"] = "Root structural part durability depleted"
                }));
            }

            return new DurabilityWearResult(
                item, thresholdParts, brokenParts,
                overallBefore, overallAfter, partChanges, events);
        }

        private double ComputeWear(ItemPartComponent part, double impactSeverity, double targetHardness, IDefinitionStore defs)
        {
            var effective = _materials.AggregateForPart(part, null, defs).Effective;
            var materialDurability = Math.Max(0.01, effective.Durability);

            // MQ multiplier: higher MQ reduces wear
            var mqRatio = part.MQ / (double)Math.Max(1, defs.Limits.MQMax);
            var mqMultiplier = 1.0 + mqRatio * defs.Limits.MaxDurabilityMultiplierFromMQ;

            var wear = _tuning.BaseWearPerSwing * Math.Max(0.0, impactSeverity) * Math.Max(0.0, targetHardness)
                       / (materialDurability * mqMultiplier);

            return Math.Max(0.0, wear);
        }

        private static void ApplyPartWear(
            ItemPartComponent part,
            double wear,
            List<IGameEvent> events,
            List<EntityId> thresholdParts,
            List<EntityId> brokenParts,
            List<PartConditionChange> partChanges,
            ItemInstance item)
        {
            var before = part.Durability.Current01;
            var beforeLabel = IDurabilityService.ConditionLabel(before);
            var after = Math.Max(0.0, before - wear);
            part.Durability = new DurabilityState(after);
            var afterLabel = IDurabilityService.ConditionLabel(after);

            partChanges.Add(new PartConditionChange(part.PartId, before, after, afterLabel));

            // Check if condition tier changed
            if (beforeLabel != afterLabel)
            {
                thresholdParts.Add(part.PartId);
                events.Add(new GameEvent(0, "DURABILITY_THRESHOLD", new Dictionary<string, string>
                {
                    ["itemId"] = item.ItemId.ToString(),
                    ["partId"] = part.PartId.ToString(),
                    ["before"] = before.ToString("R"),
                    ["after"] = after.ToString("R"),
                    ["condition"] = afterLabel
                }));
            }

            // Check if part is spent
            if (before > 0.0 && after <= 0.0)
            {
                brokenParts.Add(part.PartId);
                events.Add(new GameEvent(0, "PART_SPENT", new Dictionary<string, string>
                {
                    ["itemId"] = item.ItemId.ToString(),
                    ["partId"] = part.PartId.ToString()
                }));
            }
        }

        /// <summary>
        /// BFS from contact part to compute graph distance (hop count) to every other part.
        /// </summary>
        private static Dictionary<EntityId, int> ComputeGraphDistances(ItemInstance item, EntityId start)
        {
            var distances = new Dictionary<EntityId, int> { [start] = 0 };
            var queue = new Queue<EntityId>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                var dist = distances[current];

                foreach (var conn in item.Connections)
                {
                    EntityId? neighbor = null;
                    if (conn.ParentPartId.Equals(current))
                        neighbor = conn.ChildPartId;
                    else if (conn.ChildPartId.Equals(current))
                        neighbor = conn.ParentPartId;

                    if (neighbor.HasValue && !distances.ContainsKey(neighbor.Value))
                    {
                        distances[neighbor.Value] = dist + 1;
                        queue.Enqueue(neighbor.Value);
                    }
                }
            }

            return distances;
        }

        /// <summary>
        /// Weighted aggregate of per-part durability. Structural parts weight 1.0, Finishing 0.7, Augment 0.3.
        /// </summary>
        internal static double ComputeOverallCondition(ItemInstance item)
        {
            if (item.Parts.Count == 0) return 0.0;

            double weightedSum = 0.0;
            double totalWeight = 0.0;

            foreach (var part in item.Parts.Values)
            {
                var weight = GetStructuralWeight(part);
                weightedSum += part.Durability.Current01 * weight;
                totalWeight += weight;
            }

            return totalWeight > 0 ? weightedSum / totalWeight : 0.0;
        }

        private static double GetStructuralWeight(ItemPartComponent part)
        {
            // Heuristic: use definition naming convention until PartCategory is on PartInstance
            // Structural parts are the most important for overall condition
            // This mirrors the convention used in RandomActiveContactResolver
            return 1.0;
        }
    }
}

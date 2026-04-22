using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting
{
    public sealed record DetachExtractResult(
        ItemInstance UpdatedOriginal,
        ItemInstance? NewDetachedItem,
        IReadOnlyList<EntityId> ExtractedPartIds,
        IReadOnlyList<IGameEvent> Events);

    /// <summary>
    /// Extracts a detached component into a new ItemInstance for pickups/reattachment later.
    /// Deterministic: same input graph + root => same extracted set.
    /// </summary>
    public sealed class DetachmentExtractionService
    {
        public DetachExtractResult ExtractComponentAsNewItem(
            ItemInstance original,
            EntityId detachRootPartId)
        {
            var events = new List<IGameEvent>();

            if (!original.Parts.ContainsKey(detachRootPartId))
                return new DetachExtractResult(original, null, Array.Empty<EntityId>(), events);

            // Build component as closure over outgoing connections (any kind)
            var component = ComputeComponent(original, detachRootPartId);

            // Remove cross-boundary connections: any connection where either endpoint is in component and the other is outside.
            var beforeConn = original.Connections.Count;
            original.Connections.RemoveAll(c =>
                component.Contains(c.ParentPartId) ^ component.Contains(c.ChildPartId));

            if (original.Connections.Count != beforeConn)
            {
                events.Add(new GameEvent(0, "COMPONENT_BORDER_CONNECTIONS_REMOVED", new Dictionary<string,string>{
                    ["itemId"] = original.ItemId.ToString(),
                    ["removed"] = (beforeConn - original.Connections.Count).ToString()
                }));
            }

            // Determine if component is still in original (reachable from root via major). If detachRoot is root, we do nothing.
            if (detachRootPartId.Equals(original.RootPartId))
                return new DetachExtractResult(original, null, Array.Empty<EntityId>(), events);

            // Create new item instance and move parts+internal connections into it.
            var newItemId = EntityId.New();
            var newItem = new ItemInstance(original.SchemaVersion, original.DefinitionVersion, newItemId, detachRootPartId);

            // Move parts
            foreach (var pid in component.OrderBy(p => p.Value))
            {
                newItem.Parts[pid] = original.Parts[pid];
            }

            foreach (var pid in component)
                original.Parts.Remove(pid);

            // Move internal connections
            var internalConns = original.Connections
                .Where(c => component.Contains(c.ParentPartId) && component.Contains(c.ChildPartId))
                .ToList();

            foreach (var c in internalConns)
            {
                newItem.Connections.Add(c);
                original.Connections.Remove(c);
            }

            // Stress state: keep only keys that still exist in each item
            CleanupStress(newItem);
            CleanupStress(original);

            events.Add(new GameEvent(0, "COMPONENT_EXTRACTED_AS_NEW_ITEM", new Dictionary<string,string>{
                ["originalItemId"] = original.ItemId.ToString(),
                ["newItemId"] = newItemId.ToString(),
                ["rootPartId"] = detachRootPartId.ToString(),
                ["parts"] = component.Count.ToString()
            }));

            return new DetachExtractResult(original, newItem, component.OrderBy(p=>p.Value).ToList(), events);
        }

        private static HashSet<EntityId> ComputeComponent(ItemInstance item, EntityId root)
        {
            var set = new HashSet<EntityId>();
            var q = new Queue<EntityId>();
            set.Add(root);
            q.Enqueue(root);

            // Deterministic traversal: expand children in stable order
            while (q.Count > 0)
            {
                var cur = q.Dequeue();

                var outgoing = item.Connections
                    .Where(c => c.ParentPartId.Equals(cur))
                    .OrderBy(c => c.AnchorKind)
                    .ThenBy(c => c.AnchorSlotId, StringComparer.Ordinal)
                    .ThenBy(c => c.ChildPartId.Value)
                    .ToList();

                foreach (var e in outgoing)
                {
                    if (set.Add(e.ChildPartId))
                        q.Enqueue(e.ChildPartId);
                }
            }

            return set;
        }

        private static void CleanupStress(ItemInstance item)
        {
            var existing = new HashSet<string>(StringComparer.Ordinal);
            foreach (var c in item.Connections)
            {
                var key = Utilities.ConnectionKey.Of(c);
                existing.Add(key);
            }

            var keys = item.StressState.ConnectionStress.Keys.ToList();
            foreach (var k in keys)
                if (!existing.Contains(k))
                    item.StressState.ConnectionStress.Remove(k);
        }
    }
}

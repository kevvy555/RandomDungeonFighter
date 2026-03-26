using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    public sealed class DetachmentService : IDetachmentService
    {
        public DetachmentResult DetachParts(
            ItemInstance item,
            DetachmentRequest request,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx)
        {
            var events = new List<IGameEvent>();
            var detachedRoots = new List<EntityId>(request.RootPartsToDetach);
            var removedParts = new List<EntityId>();

            foreach (var detachedRootPartId in request.RootPartsToDetach)
            {
                if (!item.Parts.ContainsKey(detachedRootPartId))
                    continue;

                // BFS to collect the detached root and all downstream children
                var toRemove = CollectDownstreamParts(item, detachedRootPartId);

                foreach (var partId in toRemove)
                {
                    if (item.Parts.Remove(partId))
                    {
                        removedParts.Add(partId);
                        events.Add(new GameEvent(0, "PART_DETACHED", new Dictionary<string, string>
                        {
                            ["itemId"] = item.ItemId.ToString(),
                            ["partId"] = partId.ToString(),
                            ["detachRoot"] = detachedRootPartId.ToString()
                        }));
                    }
                }

                item.Connections.RemoveAll(c => toRemove.Contains(c.ParentPartId) || toRemove.Contains(c.ChildPartId));
            }

            return new DetachmentResult(item, detachedRoots, removedParts, events);
        }

        /// <summary>
        /// BFS from a root part collecting all parts reachable as children through connections.
        /// </summary>
        private static HashSet<EntityId> CollectDownstreamParts(ItemInstance item, EntityId root)
        {
            var visited = new HashSet<EntityId> { root };
            var queue = new Queue<EntityId>();
            queue.Enqueue(root);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var conn in item.Connections)
                {
                    if (conn.ParentPartId.Equals(current) && !visited.Contains(conn.ChildPartId))
                    {
                        visited.Add(conn.ChildPartId);
                        queue.Enqueue(conn.ChildPartId);
                    }
                }
            }

            return visited;
        }
    }
}

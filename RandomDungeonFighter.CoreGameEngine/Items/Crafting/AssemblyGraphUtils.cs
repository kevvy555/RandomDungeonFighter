using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting
{
    /// <summary>
    /// Deterministic graph helpers for ItemInstance (major graph + general connections).
    /// </summary>
    public static class AssemblyGraphUtils
    {
        public static IEnumerable<ConnectionInstance> MajorEdges(ItemInstance item) =>
            item.Connections.Where(c => c.AnchorKind == AnchorKind.Major);

        public static Dictionary<EntityId, List<EntityId>> BuildDirectedAdjMajor(ItemInstance item)
        {
            var adj = new Dictionary<EntityId, List<EntityId>>();
            foreach (var c in MajorEdges(item).OrderBy(c => c.ParentPartId.Value).ThenBy(c => c.ChildPartId.Value))
            {
                if (!adj.TryGetValue(c.ParentPartId, out var list))
                {
                    list = new List<EntityId>();
                    adj[c.ParentPartId] = list;
                }
                list.Add(c.ChildPartId);
            }
            return adj;
        }

        public static HashSet<EntityId> ReachableFromRootMajor(ItemInstance item)
        {
            var adj = BuildDirectedAdjMajor(item);
            var visited = new HashSet<EntityId>();
            var q = new Queue<EntityId>();
            q.Enqueue(item.RootPartId);

            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                if (!visited.Add(cur))
                    continue;

                if (adj.TryGetValue(cur, out var next))
                {
                    foreach (var n in next.OrderBy(x => x.Value))
                        q.Enqueue(n);
                }
            }

            return visited;
        }

        public static IReadOnlyList<EntityId> GetDetachedRootsAfterConnectionRemoval(ItemInstance item)
        {
            // Detached = parts not reachable from root via major edges.
            var reachable = ReachableFromRootMajor(item);

            var detached = item.Parts.Keys
                .Where(p => !reachable.Contains(p))
                .OrderBy(p => p.Value)
                .ToList();

            if (detached.Count == 0) return Array.Empty<EntityId>();

            // Determine "root parts" of each detached component:
            // a detached root is a detached node that has no incoming major edge from another detached node.
            var incoming = new HashSet<EntityId>();
            foreach (var e in MajorEdges(item))
            {
                if (detached.Contains(e.ChildPartId) && detached.Contains(e.ParentPartId))
                    incoming.Add(e.ChildPartId);
            }

            var roots = detached.Where(d => !incoming.Contains(d)).OrderBy(d => d.Value).ToList();
            return roots;
        }

        public static IReadOnlyList<EntityId> RemoveDetachedParts(ItemInstance item)
        {
            var reachable = ReachableFromRootMajor(item);
            var toRemove = item.Parts.Keys.Where(p => !reachable.Contains(p)).ToList();

            foreach (var pid in toRemove)
                item.Parts.Remove(pid);

            // Remove any connections that reference removed parts
            item.Connections.RemoveAll(c => !item.Parts.ContainsKey(c.ParentPartId) || !item.Parts.ContainsKey(c.ChildPartId));

            return toRemove.OrderBy(p => p.Value).ToList();
        }

        public static int CountUndirectedCyclesMajor(ItemInstance item)
        {
            // Undirected cycle count: E - V + C (components)
            var edges = MajorEdges(item).Select(e => (e.ParentPartId, e.ChildPartId)).ToList();
            var nodes = new HashSet<EntityId>();
            foreach (var (a,b) in edges) { nodes.Add(a); nodes.Add(b); }
            foreach (var p in item.Parts.Keys) nodes.Add(p);

            var v = nodes.Count;
            var ecount = edges.Count;
            if (v == 0) return 0;

            // build undirected adjacency
            var und = new Dictionary<EntityId, List<EntityId>>();
            foreach (var n in nodes)
                und[n] = new List<EntityId>();

            foreach (var (a,b) in edges)
            {
                und[a].Add(b);
                und[b].Add(a);
            }

            var visited = new HashSet<EntityId>();
            var components = 0;
            foreach (var n in nodes.OrderBy(x => x.Value))
            {
                if (visited.Contains(n)) continue;
                components++;

                var stack = new Stack<EntityId>();
                stack.Push(n);
                while (stack.Count > 0)
                {
                    var cur = stack.Pop();
                    if (!visited.Add(cur)) continue;
                    foreach (var nxt in und[cur].OrderBy(x => x.Value))
                        stack.Push(nxt);
                }
            }

            var cycles = ecount - v + components;
            return Math.Max(0, cycles);
        }

        public static int ComputeMaxDepthMajor(ItemInstance item)
        {
            var adj = BuildDirectedAdjMajor(item);
            var depth = new Dictionary<EntityId, int>();
            var q = new Queue<EntityId>();
            depth[item.RootPartId] = 0;
            q.Enqueue(item.RootPartId);

            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                var d = depth[cur];
                if (!adj.TryGetValue(cur, out var next)) continue;

                foreach (var n in next.OrderBy(x => x.Value))
                {
                    if (!depth.ContainsKey(n))
                    {
                        depth[n] = d + 1;
                        q.Enqueue(n);
                    }
                }
            }

            return depth.Values.Count == 0 ? 0 : depth.Values.Max();
        }

        public static int CountChildrenOnSlot(ItemInstance item, EntityId parentId, AnchorKind kind, string? anchorSlotId)
        {
            return item.Connections.Count(c =>
                c.ParentPartId.Equals(parentId) &&
                c.AnchorKind == kind &&
                string.Equals(c.AnchorSlotId, anchorSlotId, StringComparison.Ordinal));
        }
    }
}

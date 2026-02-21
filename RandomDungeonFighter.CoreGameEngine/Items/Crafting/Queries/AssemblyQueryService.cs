using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries
{
    public sealed class AssemblyQueryService : IAssemblyQueryService
    {
        public IReadOnlyList<AnchorSlotRef> GetParentAnchorSlots(
            ItemInstance item,
            EntityId parentPartId,
            AnchorKind anchorKind,
            IDefinitionStore defs)
        {
            if (!item.Parts.TryGetValue(parentPartId, out var parent))
                return Array.Empty<AnchorSlotRef>();

            if (!defs.TryGetPart(parent.DefinitionId, out var parentDef))
                return Array.Empty<AnchorSlotRef>();

            return parentDef.Anchors
                .Where(a => a.Kind == anchorKind)
                .Select(a => new AnchorSlotRef(parentPartId, a.AnchorSlotId, a.Kind))
                .OrderBy(a => a.PartId.Value)
                .ThenBy(a => a.AnchorSlotId, StringComparer.Ordinal)
                .ToList();
        }

        public AttachmentFeasibility CanAttach(
            ItemInstance item,
            EntityId parentPartId,
            EntityId childPartId,
            AnchorKind anchorKind,
            string? anchorSlotId,
            IDefinitionStore defs,
            ValidationContext ctx)
        {
            var reasons = new List<string>();

            if (!item.Parts.ContainsKey(parentPartId))
                reasons.Add("Parent part not found in item.");

            if (!item.Parts.ContainsKey(childPartId))
                reasons.Add("Child part not found in item.");

            if (parentPartId.Equals(childPartId))
                reasons.Add("Cannot attach a part to itself.");

            if (reasons.Count > 0)
                return new AttachmentFeasibility(false, reasons);

            // Require slot for Major attachments to keep things explicit.
            if (anchorKind == AnchorKind.Major && string.IsNullOrWhiteSpace(anchorSlotId))
                reasons.Add("Major attachments require an explicit anchorSlotId.");

            // Validate anchor slot existence and kind match
            if (!TryGetAnchorDef(item, parentPartId, defs, anchorKind, anchorSlotId, out var anchorDef, out var anchorIssue))
                reasons.Add(anchorIssue);

            if (reasons.Count > 0)
                return new AttachmentFeasibility(false, reasons);

            // Per-slot capacity
            var currentChildrenOnSlot = CountChildrenOnSlot(item, parentPartId, anchorKind, anchorSlotId!);
            if (!anchorDef!.AllowsMultipleChildren && currentChildrenOnSlot > 0)
                reasons.Add($"Anchor slot '{anchorSlotId}' does not allow multiple children.");

            if (currentChildrenOnSlot >= anchorDef.MaxChildren)
                reasons.Add($"Anchor slot '{anchorSlotId}' is at MaxChildren ({anchorDef.MaxChildren}).");

            // Prevent duplicate exact connection
            var exists = item.Connections.Any(c =>
                c.ParentPartId.Equals(parentPartId) &&
                c.ChildPartId.Equals(childPartId) &&
                c.AnchorKind == anchorKind &&
                string.Equals(c.AnchorSlotId, anchorSlotId, StringComparison.Ordinal));

            if (exists)
                reasons.Add("This exact connection already exists.");

            // Structural (major) graph constraints
            if (anchorKind == AnchorKind.Major)
            {
                // MaxMajorLinks
                var majorLinks = item.Connections.Count(c => c.AnchorKind == AnchorKind.Major);
                if (majorLinks + 1 > ctx.Limits.MaxMajorLinks)
                    reasons.Add($"Exceeds MaxMajorLinks ({ctx.Limits.MaxMajorLinks}).");

                // Depth estimate (shortest path depth from root)
                var depth = EstimateDirectedDepthFromRootIfAdded(item, parentPartId, childPartId);
                if (depth > ctx.Limits.MaxMajorDepth)
                    reasons.Add($"Exceeds MaxMajorDepth ({ctx.Limits.MaxMajorDepth}).");

                // Cycles allowed up to MaxCycles (undirected cycle count)
                var cyclesIfAdded = EstimateUndirectedCycleCountIfAdded(item, parentPartId, childPartId);
                if (cyclesIfAdded > ctx.Limits.MaxCycles)
                    reasons.Add($"Exceeds MaxCycles ({ctx.Limits.MaxCycles}).");

                // Prevent pathological directed loop: child already reaches parent
                if (WouldCreateDirectedLoop(item, parentPartId, childPartId))
                    reasons.Add("Would create a directed loop (child is already an ancestor of parent).");
            }

            return new AttachmentFeasibility(reasons.Count == 0, reasons);
        }

        public IReadOnlyList<SnapCandidate> GetSnapCandidates(
            ItemInstance item,
            SnapQuery query,
            IDefinitionStore defs,
            ValidationContext ctx)
        {
            if (!item.Parts.TryGetValue(query.DraggedChildPartId, out var childPart))
                return Array.Empty<SnapCandidate>();

            // Get child part definition to access its anchors
            if (!defs.TryGetPart(childPart.DefinitionId, out var childPartDef))
                return Array.Empty<SnapCandidate>();

            // Get all child anchors of the matching kind
            var childAnchors = childPartDef.Anchors.Where(a => a.Kind == query.AnchorKind).ToList();
            if (childAnchors.Count == 0)
                return Array.Empty<SnapCandidate>(); // Child has no anchors of this kind

            var slots = new List<(EntityId ParentId, AnchorDef Anchor)>();

            foreach (var p in item.Parts.Values.OrderBy(p => p.PartId.Value))
            {
                if (!defs.TryGetPart(p.DefinitionId, out var pDef))
                    continue;

                foreach (var a in pDef.Anchors.Where(a => a.Kind == query.AnchorKind))
                    slots.Add((p.PartId, a));
            }

            var candidates = new List<SnapCandidate>();

            foreach (var (parentId, parentAnchor) in slots)
            {
                if (parentId.Equals(query.DraggedChildPartId))
                    continue;

                var feasibility = CanAttach(
                    item,
                    parentId,
                    query.DraggedChildPartId,
                    query.AnchorKind,
                    parentAnchor.AnchorSlotId,
                    defs,
                    ctx);

                if (!feasibility.IsAttachable)
                    continue;

                // Get parent anchor world position
                var (pax, pay, radiusWorld, _) = GetAnchorWorldInfo(item, parentId, parentAnchor);

                // Check all child anchors to find the closest one to this parent anchor
                double closestDist = double.MaxValue;
                AnchorDef? closestChildAnchor = null;

                foreach (var childAnchor in childAnchors)
                {
                    // Calculate child anchor world position
                    var (cax, cay, _, _) = GetAnchorWorldInfo(item, query.DraggedChildPartId, childAnchor);

                    var dx = cax - pax;
                    var dy = cay - pay;
                    var dist = Math.Sqrt(dx * dx + dy * dy);

                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        closestChildAnchor = childAnchor;
                    }
                }

                if (closestChildAnchor == null)
                    continue;

                var maxDist = Math.Min(query.MaxSnapDistanceWorld, radiusWorld);
                if (closestDist > maxDist)
                    continue;

                // Score: closer is better
                var score = 1.0 - (closestDist / Math.Max(1e-9, maxDist));

                var snapped = ComputeSnappedTransform(item, parentId, query.DraggedChildPartId, query.AnchorKind, parentAnchor.AnchorSlotId, defs);

                var reasons = new List<string>
                {
                    $"Within snap radius (dist={closestDist:0.###}, max={maxDist:0.###}, child anchor: {closestChildAnchor.AnchorSlotId})."
                };

                candidates.Add(new SnapCandidate(
                    new AnchorSlotRef(parentId, parentAnchor.AnchorSlotId, query.AnchorKind),
                    score,
                    snapped,
                    reasons));
            }

            return candidates
                .OrderByDescending(c => c.Score)
                .ThenBy(c => c.Slot.PartId.Value)
                .ThenBy(c => c.Slot.AnchorSlotId, StringComparer.Ordinal)
                .Take(Math.Max(0, query.MaxResults))
                .ToList();
        }

        public SnapCandidate? GetBestSnapCandidate(
            ItemInstance item,
            SnapQuery query,
            IDefinitionStore defs,
            ValidationContext ctx)
        {
            return GetSnapCandidates(item, query, defs, ctx).FirstOrDefault();
        }

        public Transform2D ComputeSnappedTransform(
            ItemInstance item,
            EntityId parentPartId,
            EntityId childPartId,
            AnchorKind anchorKind,
            string anchorSlotId,
            IDefinitionStore defs)
        {
            // Default: if anything missing, return child's current transform unchanged
            if (!item.Parts.TryGetValue(parentPartId, out var parent))
                return item.Parts.TryGetValue(childPartId, out var c0) ? c0.Transform : new Transform2D(0, 0, 0, 1, 1);

            if (!item.Parts.TryGetValue(childPartId, out var child))
                return new Transform2D(0, 0, 0, 1, 1);

            if (!TryGetAnchorDef(item, parentPartId, defs, anchorKind, anchorSlotId, out var anchorDef, out _))
                return child.Transform;

            // Get child part definition to access its anchors
            if (!defs.TryGetPart(child.DefinitionId, out var childPartDef))
                return child.Transform;

            // Get all child anchors of the matching kind
            var childAnchors = childPartDef.Anchors.Where(a => a.Kind == anchorKind).ToList();
            if (childAnchors.Count == 0)
                return child.Transform; // Child has no anchors of this kind, can't snap

            // Get parent anchor world position
            var (pax, pay, _, snapRotDeg) = GetAnchorWorldInfo(item, parentPartId, anchorDef!);

            // Find closest child anchor to parent anchor (same logic as GetSnapCandidates)
            double closestDist = double.MaxValue;
            AnchorDef? closestChildAnchor = null;

            foreach (var childAnchor in childAnchors)
            {
                var (cax, cay, _, _) = GetAnchorWorldInfo(item, childPartId, childAnchor);
                var dx = cax - pax;
                var dy = cay - pay;
                var dist = Math.Sqrt(dx * dx + dy * dy);

                if (dist < closestDist)
                {
                    closestDist = dist;
                    closestChildAnchor = childAnchor;
                }
            }

            if (closestChildAnchor == null)
                return child.Transform; // Shouldn't happen, but safety

            // Rotation: parent rotation + suggested snap rotation
            var newRot = NormalizeDeg(parent.Transform.RotationDeg + snapRotDeg);

            // Get current world position of the child's anchor point
            var (childAnchorX, childAnchorY, _, _) = GetAnchorWorldInfo(item, childPartId, closestChildAnchor);

            // Calculate offset from child origin to its anchor in current orientation
            var childAnchorOffsetX = childAnchorX - child.Transform.X;
            var childAnchorOffsetY = childAnchorY - child.Transform.Y;

            // Rotate this offset to the new orientation
            var rotDelta = newRot - child.Transform.RotationDeg;
            var r = DegToRad(rotDelta);
            var cos = Math.Cos(r);
            var sin = Math.Sin(r);

            var rotatedOffsetX = childAnchorOffsetX * cos - childAnchorOffsetY * sin;
            var rotatedOffsetY = childAnchorOffsetX * sin + childAnchorOffsetY * cos;

            // Position child so its anchor aligns with parent anchor
            var newX = pax - rotatedOffsetX;
            var newY = pay - rotatedOffsetY;

            return new Transform2D(
                X: newX,
                Y: newY,
                RotationDeg: newRot,
                ScaleX: child.Transform.ScaleX,
                ScaleY: child.Transform.ScaleY);
        }

        public IReadOnlySet<EntityId> GetConnectedParts(ItemInstance item, EntityId startPartId)
        {
            // BFS traversal to find all parts connected to the start part (both as parent and child)
            var connectedParts = new HashSet<EntityId> { startPartId };
            var toVisit = new Queue<EntityId>();
            toVisit.Enqueue(startPartId);

            while (toVisit.Count > 0)
            {
                var currentPartId = toVisit.Dequeue();

                // Find all connections where this part is the parent
                foreach (var connection in item.Connections.Where(c => c.ParentPartId.Equals(currentPartId)))
                {
                    if (connectedParts.Add(connection.ChildPartId))
                    {
                        toVisit.Enqueue(connection.ChildPartId);
                    }
                }

                // Find all connections where this part is the child
                foreach (var connection in item.Connections.Where(c => c.ChildPartId.Equals(currentPartId)))
                {
                    if (connectedParts.Add(connection.ParentPartId))
                    {
                        toVisit.Enqueue(connection.ParentPartId);
                    }
                }
            }

            return connectedParts;
        }

        // -------------------------
        // Helpers
        // -------------------------

        private static bool TryGetAnchorDef(
            ItemInstance item,
            EntityId parentPartId,
            IDefinitionStore defs,
            AnchorKind kind,
            string? anchorSlotId,
            out AnchorDef? anchorDef,
            out string issue)
        {
            anchorDef = null;
            issue = string.Empty;

            if (!item.Parts.TryGetValue(parentPartId, out var parent))
            {
                issue = "Parent part instance not found.";
                return false;
            }

            if (!defs.TryGetPart(parent.DefinitionId, out var parentDef))
            {
                issue = "Parent part definition not found.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(anchorSlotId))
            {
                issue = "anchorSlotId is required.";
                return false;
            }

            anchorDef = parentDef.Anchors.FirstOrDefault(a =>
                a.Kind == kind &&
                string.Equals(a.AnchorSlotId, anchorSlotId, StringComparison.Ordinal));

            if (anchorDef is null)
            {
                issue = $"Anchor slot '{anchorSlotId}' not found for kind '{kind}'.";
                return false;
            }

            return true;
        }

        private static int CountChildrenOnSlot(ItemInstance item, EntityId parentId, AnchorKind kind, string anchorSlotId)
        {
            return item.Connections.Count(c =>
                c.ParentPartId.Equals(parentId) &&
                c.AnchorKind == kind &&
                string.Equals(c.AnchorSlotId, anchorSlotId, StringComparison.Ordinal));
        }

        private static (double ax, double ay, double radiusWorld, double snapRotationDeg) GetAnchorWorldInfo(ItemInstance item, EntityId parentId, AnchorDef anchorDef)
        {
            var parent = item.Parts[parentId];

            var vis = anchorDef.Visual;

            var localX = vis?.LocalX ?? 0.0;
            var localY = vis?.LocalY ?? 0.0;
            var snapRot = vis?.SnapRotationDeg ?? 0.0;
            var snapRadiusLocal = vis?.SnapRadiusLocal ?? 0.25;

            // Scale local by parent scale
            var sx = localX * parent.Transform.ScaleX;
            var sy = localY * parent.Transform.ScaleY;

            // Rotate by parent rotation (deg)
            var r = DegToRad(parent.Transform.RotationDeg);
            var cos = Math.Cos(r);
            var sin = Math.Sin(r);

            var rx = sx * cos - sy * sin;
            var ry = sx * sin + sy * cos;

            var ax = parent.Transform.X + rx;
            var ay = parent.Transform.Y + ry;

            var radiusWorld = snapRadiusLocal * ((Math.Abs(parent.Transform.ScaleX) + Math.Abs(parent.Transform.ScaleY)) * 0.5);

            return (ax, ay, radiusWorld, snapRot);
        }

        private static double DegToRad(double deg) => deg * (Math.PI / 180.0);

        private static double NormalizeDeg(double deg)
        {
            var d = deg % 360.0;
            if (d < 0) d += 360.0;
            return d;
        }

        // Major graph: directed loop check (parent->child edges)
        private static bool WouldCreateDirectedLoop(ItemInstance item, EntityId parent, EntityId child)
        {
            // If parent is reachable from child already, adding parent->child closes a directed loop.
            var adj = BuildDirectedMajorAdj(item);

            var visited = new HashSet<EntityId>();
            var stack = new Stack<EntityId>();
            stack.Push(child);

            while (stack.Count > 0)
            {
                var cur = stack.Pop();
                if (!visited.Add(cur))
                    continue;

                if (cur.Equals(parent))
                    return true;

                if (adj.TryGetValue(cur, out var next))
                    foreach (var n in next)
                        stack.Push(n);
            }

            return false;
        }

        private static Dictionary<EntityId, List<EntityId>> BuildDirectedMajorAdj(ItemInstance item)
        {
            var adj = new Dictionary<EntityId, List<EntityId>>();
            foreach (var c in item.Connections.Where(c => c.AnchorKind == AnchorKind.Major))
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

        private static int EstimateUndirectedCycleCountIfAdded(ItemInstance item, EntityId parent, EntityId child)
        {
            // Undirected cycles = E - V + C (components) for each connected subgraph; global version uses totals.
            var edges = item.Connections
                .Where(c => c.AnchorKind == AnchorKind.Major)
                .Select(c => (A: c.ParentPartId, B: c.ChildPartId))
                .ToList();

            edges.Add((parent, child));

            var involved = new HashSet<EntityId>();
            foreach (var (a, b) in edges)
            {
                involved.Add(a);
                involved.Add(b);
            }

            var v = involved.Count;
            var e = edges.Count;

            if (v == 0) return 0;

            // Count components using DFS in undirected adjacency
            var und = new Dictionary<EntityId, List<EntityId>>();
            foreach (var (a, b) in edges)
            {
                if (!und.TryGetValue(a, out var la)) und[a] = la = new List<EntityId>();
                if (!und.TryGetValue(b, out var lb)) und[b] = lb = new List<EntityId>();
                la.Add(b);
                lb.Add(a);
            }

            var visited = new HashSet<EntityId>();
            var components = 0;

            foreach (var node in involved.OrderBy(x => x.Value))
            {
                if (visited.Contains(node)) continue;
                components++;

                var stack = new Stack<EntityId>();
                stack.Push(node);

                while (stack.Count > 0)
                {
                    var cur = stack.Pop();
                    if (!visited.Add(cur)) continue;
                    if (und.TryGetValue(cur, out var ns))
                        foreach (var n in ns) stack.Push(n);
                }
            }

            var cycles = e - v + components;
            return Math.Max(0, cycles);
        }

        private static int EstimateDirectedDepthFromRootIfAdded(ItemInstance item, EntityId parent, EntityId child)
        {
            // Depth as shortest-path distance from root in directed major edges after adding edge.
            var root = item.RootPartId;

            var adj = BuildDirectedMajorAdj(item);
            if (!adj.TryGetValue(parent, out var list))
                adj[parent] = list = new List<EntityId>();

            list.Add(child);

            var depth = new Dictionary<EntityId, int>();
            var q = new Queue<EntityId>();
            depth[root] = 0;
            q.Enqueue(root);

            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                var d = depth[cur];

                if (!adj.TryGetValue(cur, out var next))
                    continue;

                foreach (var n in next.OrderBy(x => x.Value))
                {
                    if (!depth.ContainsKey(n))
                    {
                        depth[n] = d + 1;
                        q.Enqueue(n);
                    }
                }
            }

            return depth.TryGetValue(child, out var childDepth) ? childDepth : 0;
        }
    }
}

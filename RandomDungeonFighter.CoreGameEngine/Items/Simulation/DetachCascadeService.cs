using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    /// <summary>
    /// After an initial detachment, re-evaluates remaining joints.
    /// If removing parts changed tolerances such that accumulated stress now exceeds tolerance,
    /// further detachments cascade. Bounded by <see cref="HardLimitsDef.MaxDetachCascadeIterations"/>.
    /// </summary>
    public sealed class DetachCascadeService : IDetachCascadeService
    {
        private readonly IMaterialAggregationService _materials;
        private readonly IDetachmentService _detach;
        private readonly IValidationService _validation;

        public DetachCascadeService(
            IMaterialAggregationService materials,
            IDetachmentService detach,
            IValidationService validation)
        {
            _materials = materials;
            _detach = detach;
            _validation = validation;
        }

        public DetachCascadeResult Resolve(ItemInstance item, IDefinitionStore defs, HardLimitsDef limits)
        {
            var allDetachedRoots = new List<EntityId>();
            var allEvents = new List<IGameEvent>();
            var ctx = new ValidationContext(GameMode.PvE, defs.DefinitionVersion, limits, ValidationScope.Runtime);

            for (var iteration = 0; iteration < limits.MaxDetachCascadeIterations; iteration++)
            {
                var failedChildParts = FindOverstressedJoints(item, defs);

                if (failedChildParts.Count == 0)
                    break;

                allEvents.Add(new GameEvent(0, "CASCADE_ITERATION", new Dictionary<string, string>
                {
                    ["itemId"] = item.ItemId.ToString(),
                    ["iteration"] = iteration.ToString(),
                    ["failedJoints"] = failedChildParts.Count.ToString()
                }));

                var request = new DetachmentRequest(item.ItemId, failedChildParts);
                var result = _detach.DetachParts(item, request, defs, _validation, ctx);
                item = result.Item;

                allDetachedRoots.AddRange(result.DetachedRootParts);
                allEvents.AddRange(result.Events);

                // Clean up stress entries for removed connections
                CleanupStressForMissingConnections(item);
            }

            if (allDetachedRoots.Count > 0)
            {
                allEvents.Add(new GameEvent(0, "CASCADE_COMPLETE", new Dictionary<string, string>
                {
                    ["itemId"] = item.ItemId.ToString(),
                    ["totalDetachedRoots"] = allDetachedRoots.Count.ToString()
                }));
            }

            return new DetachCascadeResult(item, allDetachedRoots, allEvents);
        }

        /// <summary>
        /// Checks all remaining joints: if accumulated stress > recomputed tolerance, the child side fails.
        /// </summary>
        private List<EntityId> FindOverstressedJoints(ItemInstance item, IDefinitionStore defs)
        {
            var failedChildren = new List<EntityId>();

            foreach (var conn in item.Connections)
            {
                if (conn.AnchorKind != AnchorKind.Major)
                    continue;

                var key = ConnectionKey.Of(conn);
                if (!item.StressState.ConnectionStress.TryGetValue(key, out var stress))
                    continue;

                if (stress <= 0.0)
                    continue;

                var tolerance = ComputeJointTolerance(item, conn, defs);
                if (stress > tolerance)
                {
                    failedChildren.Add(conn.ChildPartId);
                }
            }

            return failedChildren;
        }

        private double ComputeJointTolerance(ItemInstance item, ConnectionInstance joint, IDefinitionStore defs)
        {
            if (!item.Parts.TryGetValue(joint.ParentPartId, out var parent) ||
                !item.Parts.TryGetValue(joint.ChildPartId, out var child))
            {
                return 0.0;
            }

            var pEff = _materials.AggregateForPart(parent, null, defs).Effective;
            var cEff = _materials.AggregateForPart(child, null, defs).Effective;

            var pGeo = Math.Max(0.05, Math.Abs(parent.Transform.ScaleX * parent.Transform.ScaleY));
            var cGeo = Math.Max(0.05, Math.Abs(child.Transform.ScaleX * child.Transform.ScaleY));

            var strength = (pEff.StructuralStrength + cEff.StructuralStrength) * 0.5;
            var geo = (pGeo + cGeo) * 0.5;
            var baseMul = 10.0;

            var tol = Math.Max(1e-6, strength * geo * baseMul);
            tol = Math.Min(tol, defs.Limits.MaxStress);
            return tol;
        }

        private static void CleanupStressForMissingConnections(ItemInstance item)
        {
            var existing = item.Connections.Select(ConnectionKey.Of).ToHashSet(StringComparer.Ordinal);
            var keys = item.StressState.ConnectionStress.Keys.ToList();
            foreach (var k in keys)
                if (!existing.Contains(k))
                    item.StressState.ConnectionStress.Remove(k);
        }
    }
}

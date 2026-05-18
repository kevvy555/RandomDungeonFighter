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
using RandomDungeonFighter.CoreGameEngine.Services.Mining;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    /// <summary>
    /// After an initial detachment, re-evaluates remaining joints whose accumulated damage exceeds capacity.
    /// </summary>
    public sealed class DetachCascadeService : IDetachCascadeService
    {
        private readonly JointCapacityCalculator _jointCapacity;
        private readonly IDetachmentService _detach;
        private readonly IValidationService _validation;

        public DetachCascadeService(
            IMaterialAggregationService materials,
            IDetachmentService detach,
            IValidationService validation,
            CombatTuning? tuning = null)
        {
            _jointCapacity = new JointCapacityCalculator(materials, tuning);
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

                StructuralStressService.CleanupStressForMissingConnections(item);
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

        private List<EntityId> FindOverstressedJoints(ItemInstance item, IDefinitionStore defs)
        {
            var failedChildren = new List<EntityId>();

            foreach (var conn in item.Connections)
            {
                if (conn.AnchorKind != AnchorKind.Major)
                    continue;

                var capacity = _jointCapacity.ComputeCapacity(item, conn, defs);
                if (_jointCapacity.IsJointOverCapacity(item, conn, defs, capacity))
                    failedChildren.Add(conn.ChildPartId);
            }

            return failedChildren;
        }
    }
}

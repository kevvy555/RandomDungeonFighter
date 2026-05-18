using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Magic;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    /// <summary>
    /// Accumulates per-joint impact damage on <see cref="ItemStressState.ConnectionStress"/>.
    /// Detaches the child subtree when accumulated damage reaches joint capacity (physical or magic-effective).
    /// </summary>
    public sealed class StructuralStressService : IStructuralStressService
    {
        private readonly IImpactResolver _impact;
        private readonly IDerivedStatsService _derived;
        private readonly JointCapacityCalculator _jointCapacity;
        private readonly IDetachmentService _detach;
        private readonly IMagicalReinforcementService _reinforce;
        private readonly IMagicDependencyService _dep;
        private readonly CombatTuning _tuning;

        public StructuralStressService(
            IImpactResolver impact,
            IDerivedStatsService derived,
            IMaterialAggregationService materials,
            IDetachmentService detach,
            IMagicalReinforcementService reinforce,
            IMagicDependencyService dep,
            CombatTuning? tuning = null)
        {
            _impact = impact;
            _derived = derived;
            _jointCapacity = new JointCapacityCalculator(materials, tuning);
            _detach = detach;
            _reinforce = reinforce;
            _dep = dep;
            _tuning = tuning ?? CombatTuning.Default;
        }

        public StressApplyResult ApplyImpact(
            ItemInstance item,
            ImpactRequest request,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx)
        {
            var events = new List<IGameEvent>();
            var notes = new List<string>();

            var contact = request.ContactPartId.HasValue
                ? request.ContactPartId.Value
                : _impact.SelectActiveContactPart(item, defs, request.ContactSelectionRoll);

            var wielder = new MinimalCreatureStats(request.AttackerCharacterId)
            {
                LifeforceCurrent = request.LifeforceCurrent,
                LifeforceMax = request.LifeforceMax,
                LifeforceRegenPerSecond = request.LifeforceRegenPerSecond
            };
            var derived = _derived.ComputeItem(item, wielder, defs);

            var strikeEnergy = JointDamageCalculator.ComputeStrikeEnergy(
                derived, contact, request.WielderStrength, request.ImpactMode, _tuning);
            var appliedDamage = JointDamageCalculator.ComputeHitDamage(
                strikeEnergy,
                request.StrikeIntensity,
                request.TargetHardnessMultiplier,
                request.IsHeavyStrike);

            var incomingMajor = item.Connections
                .Where(c => c.AnchorKind == AnchorKind.Major && c.ChildPartId.Equals(contact))
                .OrderBy(c => c.ParentPartId.Value)
                .ThenBy(c => c.AnchorSlotId, StringComparer.Ordinal)
                .FirstOrDefault();

            if (incomingMajor is null)
            {
                notes.Add("Contact part has no incoming MAJOR joint; no joint damage applied.");
                var res0 = new ImpactResolution(
                    ContactPartId: contact,
                    DamagePotential: derived.DamagePotential,
                    AppliedImpactStress: appliedDamage,
                    JointTolerance: double.PositiveInfinity,
                    JointFailed: false,
                    DetachedRootParts: Array.Empty<EntityId>(),
                    Notes: notes);
                events.Add(new GameEvent(0, "IMPACT_NO_JOINT", new Dictionary<string, string>
                {
                    ["itemId"] = item.ItemId.ToString(),
                    ["contactPartId"] = contact.ToString(),
                }));
                return new StressApplyResult(item, res0, events);
            }

            var physicalCapacity = _jointCapacity.ComputeCapacity(item, incomingMajor, defs);

            var key = ConnectionKey.Of(incomingMajor);
            var prior = item.StressState.ConnectionStress.TryGetValue(key, out var v0) ? v0 : 0.0;
            var now = prior + appliedDamage;
            item.StressState.ConnectionStress[key] = now;

            var decision = _reinforce.ReinforceJointIfNeeded(item, incomingMajor, now, physicalCapacity, wielder, defs);
            var effectiveCapacity = decision.EffectiveTolerance;

            var magicDependent = decision.ReinforcementApplied && now > physicalCapacity;
            _dep.MarkMagicDependentJoint(item, incomingMajor, magicDependent);

            if (decision.ReinforcementApplied)
            {
                events.Add(new GameEvent(0, "MAGIC_REINFORCEMENT_APPLIED", new Dictionary<string, string>
                {
                    ["itemId"] = item.ItemId.ToString(),
                    ["jointKey"] = key,
                    ["provided"] = decision.ReinforcementProvided.ToString("R"),
                    ["lifeforceDrained"] = decision.LifeforceDrained.ToString("R"),
                    ["lifeforceRemaining"] = wielder.LifeforceCurrent.ToString("R")
                }));
            }
            else if (decision.ReinforcementFailed && decision.LifeforceDrained > 0)
            {
                events.Add(new GameEvent(0, "MAGIC_REINFORCEMENT_FAILED", new Dictionary<string, string>
                {
                    ["itemId"] = item.ItemId.ToString(),
                    ["jointKey"] = key,
                    ["lifeforceDrained"] = decision.LifeforceDrained.ToString("R"),
                    ["lifeforceRemaining"] = wielder.LifeforceCurrent.ToString("R")
                }));
            }

            var failed = now >= effectiveCapacity;

            events.Add(new GameEvent(0, "IMPACT_STRESS_APPLIED", new Dictionary<string, string>
            {
                ["itemId"] = item.ItemId.ToString(),
                ["contactPartId"] = contact.ToString(),
                ["jointKey"] = key,
                ["jointDamageApplied"] = appliedDamage.ToString("R"),
                ["jointDamageTotal"] = now.ToString("R"),
                ["capacityPhysical"] = physicalCapacity.ToString("R"),
                ["capacityEffective"] = effectiveCapacity.ToString("R")
            }));

            IReadOnlyList<EntityId> detachedRoots = Array.Empty<EntityId>();

            if (failed)
            {
                notes.Add("Joint failed: accumulated damage >= capacity.");
                var detReq = new DetachmentRequest(item.ItemId, new[] { incomingMajor.ChildPartId });
                var detRes = _detach.DetachParts(item, detReq, defs, validation, ctx);
                item = detRes.Item;
                detachedRoots = detRes.DetachedRootParts;

                CleanupStressForMissingConnections(item);

                events.Add(new GameEvent(0, "JOINT_FAILED", new Dictionary<string, string>
                {
                    ["itemId"] = item.ItemId.ToString(),
                    ["jointKey"] = key,
                    ["detachedRoot"] = incomingMajor.ChildPartId.ToString()
                }));
                events.AddRange(detRes.Events);

                _dep.Cleanup(item);
            }

            var res = new ImpactResolution(
                ContactPartId: contact,
                DamagePotential: derived.DamagePotential,
                AppliedImpactStress: appliedDamage,
                JointTolerance: effectiveCapacity,
                JointFailed: failed,
                DetachedRootParts: detachedRoots,
                Notes: notes);

            return new StressApplyResult(item, res, events);
        }

        internal static void CleanupStressForMissingConnections(ItemInstance item)
        {
            var existing = item.Connections.Select(ConnectionKey.Of).ToHashSet(StringComparer.Ordinal);
            var keys = item.StressState.ConnectionStress.Keys.ToList();
            foreach (var k in keys)
            {
                if (!existing.Contains(k))
                    item.StressState.ConnectionStress.Remove(k);
            }
        }
    }
}

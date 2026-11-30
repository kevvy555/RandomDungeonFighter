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

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    /// <summary>
    /// Applies impact stress and triggers immediate detachment when stress exceeds tolerance.
    /// Magic tolerance and instability hooks will be added later; this is physical-only baseline.
    /// </summary>
    public sealed class StructuralStressService : IStructuralStressService
    {
        private readonly IImpactResolver _impact;
        private readonly IDerivedStatsService _derived;
        private readonly IMaterialAggregationService _materials;
        private readonly IDetachmentService _detach;
        private readonly IMagicalReinforcementService _reinforce;
        private readonly IMagicDependencyService _dep;
public StructuralStressService(
            IImpactResolver impact,
            IDerivedStatsService derived,
            IMaterialAggregationService materials,
            IDetachmentService detach,
            IMagicalReinforcementService reinforce,
            IMagicDependencyService dep)
        {
            _impact = impact;
            _derived = derived;
            _materials = materials;
            _detach = detach;
            _reinforce = reinforce;
            _dep = dep;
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

            // Select active contact part (deterministic given roll+state)
            var contact = request.ForcedContactPartId is { } forced&&item.Parts.ContainsKey(forced)
                ?forced:_impact.SelectActiveContactPart(item, defs, request.ContactSelectionRoll);

            // Compute derived stats for damage potential baseline
            var wielder = new MinimalCreatureStats(request.AttackerCharacterId)
            {
                LifeforceCurrent = request.LifeforceCurrent,
                LifeforceMax = request.LifeforceMax,
                LifeforceRegenPerSecond = request.LifeforceRegenPerSecond
            };
            var derived = _derived.ComputeItem(item, wielder, defs);

            // Impact stress scalar: strike intensity * target hardness
            var intensity = Clamp01(request.StrikeIntensity);
            var hardness = Math.Max(0.0, request.TargetHardnessMultiplier);

            // Baseline "damage potential" and stress magnitude are linked, but not identical.
            // Here: stress ~ damagePotential * intensity * hardness, with heavy strike multiplier.
            var heavyMul = request.IsHeavyStrike ? 1.35 : 1.0;
            var appliedStress = derived.DamagePotential * intensity * hardness * heavyMul;

            // Determine which joint receives stress: incoming MAJOR connection to the contact part
            var incomingMajor = item.Connections
                .Where(c => c.AnchorKind == AnchorKind.Major && c.ChildPartId.Equals(contact))
                .OrderBy(c => c.ParentPartId.Value)
                .ThenBy(c => c.AnchorSlotId, StringComparer.Ordinal)
                .FirstOrDefault();

            if (incomingMajor is null)
            {
                notes.Add("Contact part has no incoming MAJOR joint; stress applied to root-safety clamp.");
                // If contact is root, no joint to fail.
                var res0 = new ImpactResolution(
                    ContactPartId: contact,
                    DamagePotential: derived.DamagePotential,
                    AppliedImpactStress: appliedStress,
                    JointTolerance: double.PositiveInfinity,
                    JointFailed: false,
                    DetachedRootParts: Array.Empty<EntityId>(),
                    Notes: notes);
                events.Add(new GameEvent(0, "IMPACT_NO_JOINT", new Dictionary<string,string>{
                    ["itemId"] = item.ItemId.ToString(),
                    ["contactPartId"] = contact.ToString(),
                }));
                return new StressApplyResult(item, res0, events);
            }

            // Compute tolerance for that joint using child+parent material strengths and scale proxy
            var physicalTol = ComputeJointTolerance(item, incomingMajor, defs);

            // Accumulate stress on that joint key
            var key = ConnectionKey.Of(incomingMajor);
            var prior = item.StressState.ConnectionStress.TryGetValue(key, out var v0) ? v0 : 0.0;
            var now = prior + appliedStress;
            item.StressState.ConnectionStress[key] = now;

            // Apply magical reinforcement (tolerance increase) if needed
            var decision = _reinforce.ReinforceJointIfNeeded(item, incomingMajor, now, physicalTol, wielder, defs);
            var effectiveTol = decision.EffectiveTolerance;

            // If reinforcement was required (stress > physical) AND applied, the joint is magic-dependent.
            var magicDependent = decision.ReinforcementApplied && (now > physicalTol);
            _dep.MarkMagicDependentJoint(item, incomingMajor, magicDependent);


            if (decision.ReinforcementApplied)
            {
                events.Add(new GameEvent(0, "MAGIC_REINFORCEMENT_APPLIED", new Dictionary<string,string>{
                    ["itemId"] = item.ItemId.ToString(),
                    ["jointKey"] = key,
                    ["provided"] = decision.ReinforcementProvided.ToString("R"),
                    ["lifeforceDrained"] = decision.LifeforceDrained.ToString("R"),
                    ["lifeforceRemaining"] = wielder.LifeforceCurrent.ToString("R")
                }));
            }
            else if (decision.ReinforcementFailed && decision.LifeforceDrained > 0)
            {
                events.Add(new GameEvent(0, "MAGIC_REINFORCEMENT_FAILED", new Dictionary<string,string>{
                    ["itemId"] = item.ItemId.ToString(),
                    ["jointKey"] = key,
                    ["lifeforceDrained"] = decision.LifeforceDrained.ToString("R"),
                    ["lifeforceRemaining"] = wielder.LifeforceCurrent.ToString("R")
                }));
            }

            var failed = now > effectiveTol;

            events.Add(new GameEvent(0, "IMPACT_STRESS_APPLIED", new Dictionary<string,string>{
                ["itemId"] = item.ItemId.ToString(),
                ["contactPartId"] = contact.ToString(),
                ["jointKey"] = key,
                ["stressApplied"] = appliedStress.ToString("R"),
                ["stressTotal"] = now.ToString("R"),
                ["tolerancePhysical"] = physicalTol.ToString("R"),
                ["toleranceEffective"] = effectiveTol.ToString("R")
            }));

            IReadOnlyList<EntityId> detachedRoots = Array.Empty<EntityId>();

            if (failed)
            {
                // Immediate detachment rule: detach the child side of the failing joint.
                notes.Add("Joint failed: stress > tolerance. Immediate detachment.");
                var detReq = new DetachmentRequest(item.ItemId, new[] { incomingMajor.ChildPartId });
                var detRes = _detach.DetachParts(item, detReq, defs, validation, ctx);
                item = detRes.Item;
                detachedRoots = detRes.DetachedRootParts;

                // Clear stress entries for removed connections (best effort)
                CleanupStressForMissingConnections(item);

                events.Add(new GameEvent(0, "JOINT_FAILED", new Dictionary<string,string>{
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
                AppliedImpactStress: appliedStress,
                JointTolerance: effectiveTol,
                JointFailed: failed,
                DetachedRootParts: detachedRoots,
                Notes: notes);

            return new StressApplyResult(item, res, events,decision.LifeforceDrained);
        }

        private double ComputeJointTolerance(ItemInstance item, ConnectionInstance joint, IDefinitionStore defs)
        {
            // Tolerance from both sides, using effective structural strength and a geometry proxy.
            var parent = item.Parts[joint.ParentPartId];
            var child = item.Parts[joint.ChildPartId];

            var pEff = _materials.AggregateForPart(parent, null, defs).Effective;
            var cEff = _materials.AggregateForPart(child, null, defs).Effective;

            // Geometry proxy: scale product influences cross-section; keep bounded.
            var pGeo = Math.Max(0.05, Math.Abs(parent.Transform.ScaleX * parent.Transform.ScaleY));
            var cGeo = Math.Max(0.05, Math.Abs(child.Transform.ScaleX * child.Transform.ScaleY));

            // Joint tolerance: average strength * average geo * global multiplier
            var strength = (pEff.StructuralStrength + cEff.StructuralStrength) * 0.5;
            var geo = (pGeo + cGeo) * 0.5;

            // Global scaling constant to map "damagePotential" units into stress units.
            // This is a placeholder; you'll tune it when you calibrate combat numbers.
            var baseMul = 10.0;

            // Quality indirectly already influenced via effective props; additional AQ hook later.
            var tol = Math.Max(1e-6, strength * geo * baseMul);

            // Clamp to hard max for safety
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

        private static double Clamp01(double v) => v < 0 ? 0 : (v > 1 ? 1 : v);
    }
}

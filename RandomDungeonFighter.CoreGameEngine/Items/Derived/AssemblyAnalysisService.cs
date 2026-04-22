using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Derived
{
    /// <summary>
    /// Design-time analysis service for the Assembly Canvas.
    /// Provides static stress, magic-dependency, and instability-risk estimates
    /// using the same formulas as the runtime services (MagicalReinforcementService,
    /// MagicCollapseService, InstabilityEngine) but without side-effects.
    /// </summary>
    public sealed class AssemblyAnalysisService : IAssemblyAnalysisService
    {
        private readonly IMaterialAggregationService _materials;

        // Gravity constant for design-time weight stress
        private const double GravityFactor = 9.81;

        // Design-load strike intensity for worst-case preview
        private const double DesignLoadIntensity = 0.5;

        public AssemblyAnalysisService(IMaterialAggregationService materials)
        {
            _materials = materials;
        }

        public AssemblyAnalysisResult Analyze(
            ItemInstance item,
            ICreatureStats wielder,
            IDefinitionStore defs)
        {
            var limits = defs.Limits;

            // ── Per-part mass cache ──────────────────────────────────
            var partMass = new Dictionary<Common.EntityId, double>();
            double totalMass = 0;
            double totalConductivity = 0;
            double totalAffinity = 0;
            int resolvedParts = 0;

            foreach (var kvp in item.Parts)
            {
                double mass = 0;
                try
                {
                    var agg = _materials.AggregateForPart(kvp.Value, null, defs);
                    if (defs.TryGetPart(kvp.Value.DefinitionId, out var pDef))
                    {
                        var volume = pDef.DefaultWidth * pDef.DefaultHeight
                                     * kvp.Value.Transform.ScaleX * kvp.Value.Transform.ScaleY;
                        mass = agg.Effective.Density * volume / 1000.0;
                    }
                    totalConductivity += agg.Effective.MagicalConductivity;
                    totalAffinity += agg.Effective.MagicalAffinity;
                    resolvedParts++;
                }
                catch { /* unresolvable material */ }

                partMass[kvp.Key] = mass;
                totalMass += mass;
            }

            double avgConductivity = resolvedParts > 0 ? totalConductivity / resolvedParts : 0;
            double avgAffinity = resolvedParts > 0 ? totalAffinity / resolvedParts : 0;

            // ── Connection stress analysis ───────────────────────────
            var connectionEntries = new List<ConnectionStressEntry>();
            double maxGravityStress = 0;
            double maxDesignLoadStress = 0;
            double minTolerance = double.MaxValue;

            foreach (var conn in item.Connections)
            {
                // Gravity stress: sum of child subtree mass × gravity
                var childSubtreeMass = ComputeSubtreeMass(item, conn.ChildPartId, partMass);
                var gravityStress = childSubtreeMass * GravityFactor;

                // Design-load stress: simulated moderate strike transmitted through connection
                var designLoadStress = DesignLoadIntensity * totalMass * GravityFactor;

                // Tolerance: structural strength of weakest side of connection
                double tolerance = 100.0;
                try
                {
                    if (item.Parts.TryGetValue(conn.ParentPartId, out var parentPart) &&
                        item.Parts.TryGetValue(conn.ChildPartId, out var childPart))
                    {
                        var pAgg = _materials.AggregateForPart(parentPart, null, defs);
                        var cAgg = _materials.AggregateForPart(childPart, null, defs);
                        tolerance = Math.Min(pAgg.Effective.StructuralStrength, cAgg.Effective.StructuralStrength) * 100.0;
                    }
                }
                catch { /* use default tolerance */ }

                var combinedStress = gravityStress + designLoadStress;
                var rating = RateStress(combinedStress, tolerance);

                var parentName = GetPartName(item, conn.ParentPartId, defs);
                var childName = GetPartName(item, conn.ChildPartId, defs);

                connectionEntries.Add(new ConnectionStressEntry(
                    parentName, childName, gravityStress, designLoadStress, tolerance, rating));

                maxGravityStress = Math.Max(maxGravityStress, gravityStress);
                maxDesignLoadStress = Math.Max(maxDesignLoadStress, designLoadStress);
                if (tolerance < minTolerance) minTolerance = tolerance;
            }

            if (minTolerance == double.MaxValue) minTolerance = 100.0;

            var worstCombined = maxGravityStress + maxDesignLoadStress;
            var stressHeadroom = minTolerance - worstCombined;
            var overallStressRating = RateStress(worstCombined, minTolerance);

            // ── Magic dependency ─────────────────────────────────────
            bool isMagicDep = item.MagicState.IsMagicDependent;
            int magicJoints = item.MagicState.MagicDependentJoints.Count;

            // Estimated reinforcement cost per hit (from MagicalReinforcementService formula)
            double estReinforcementCostPerHit = 0;
            if (isMagicDep && magicJoints > 0)
            {
                var efficiency = 1.0 + (avgConductivity * 0.75) + (avgAffinity * 0.25);
                var costPerStress = limits.ReinforcementLifeforceCostPerStress;
                var avgStressPerHit = DesignLoadIntensity * totalMass * GravityFactor;
                estReinforcementCostPerHit = (avgStressPerHit * costPerStress) / efficiency;
            }

            // Estimated passive drain per minute (from MagicCollapseService formula)
            double estPassiveDrain = 0;
            if (isMagicDep && magicJoints > 0 && wielder != null)
            {
                var basePerMin = limits.MaxPassiveDrainFractionPerMinute * wielder.LifeforceMax;
                estPassiveDrain = Math.Min(basePerMin, basePerMin * Math.Min(1.0, 0.10 * magicJoints));
            }

            // ── Instability risk ─────────────────────────────────────
            double totalInstability = 0;
            foreach (var part in item.Parts.Values)
                totalInstability += part.Instability.Current;

            double avgInstability = item.Parts.Count > 0 ? totalInstability / item.Parts.Count : 0;
            double instabHeadroom = limits.InstabilityCriticalThreshold - item.MagicState.InstabilityLevel;

            string instabilityRating;
            if (item.MagicState.InstabilityLevel >= limits.InstabilityCollapseThreshold)
                instabilityRating = "COLLAPSE";
            else if (item.MagicState.InstabilityLevel >= limits.InstabilityCriticalThreshold)
                instabilityRating = "CRITICAL";
            else if (item.MagicState.InstabilityLevel >= limits.InstabilityCriticalThreshold * 0.5)
                instabilityRating = "Elevated";
            else
                instabilityRating = "Stable";

            return new AssemblyAnalysisResult(
                GravityStress: maxGravityStress,
                DesignLoadStress: maxDesignLoadStress,
                PhysicalTolerance: minTolerance,
                StressHeadroom: stressHeadroom,
                StressRating: overallStressRating,
                IsMagicDependent: isMagicDep,
                MagicDependentJointCount: magicJoints,
                EstimatedReinforcementCostPerHit: estReinforcementCostPerHit,
                EstimatedPassiveDrainPerMinute: estPassiveDrain,
                AvgConductivity: avgConductivity,
                AvgAffinity: avgAffinity,
                TotalPartInstability: totalInstability,
                AvgPartInstability: avgInstability,
                InstabilityRating: instabilityRating,
                InstabilityHeadroom: instabHeadroom,
                ConnectionStresses: connectionEntries);
        }

        private double ComputeSubtreeMass(
            ItemInstance item, Common.EntityId rootId,
            Dictionary<Common.EntityId, double> partMass)
        {
            var visited = new HashSet<Common.EntityId>();
            var stack = new Stack<Common.EntityId>();
            stack.Push(rootId);
            double total = 0;

            while (stack.Count > 0)
            {
                var current = stack.Pop();
                if (!visited.Add(current)) continue;

                partMass.TryGetValue(current, out var m);
                total += m;

                foreach (var conn in item.Connections)
                {
                    if (conn.ParentPartId == current && !visited.Contains(conn.ChildPartId))
                        stack.Push(conn.ChildPartId);
                }
            }

            return total;
        }

        private static string RateStress(double stress, double tolerance)
        {
            if (tolerance <= 0) return "FAIL";
            var ratio = stress / tolerance;
            if (ratio >= 1.0) return "FAIL";
            if (ratio >= 0.75) return "High";
            if (ratio >= 0.5) return "Moderate";
            if (ratio >= 0.25) return "Low";
            return "Minimal";
        }

        private static string GetPartName(ItemInstance item, Common.EntityId partId, IDefinitionStore defs)
        {
            if (item.Parts.TryGetValue(partId, out var part) &&
                defs.TryGetPart(part.DefinitionId, out var def))
                return def.DisplayName;
            return partId.ToString();
        }
    }
}

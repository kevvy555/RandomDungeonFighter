using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Derived
{
    /// <summary>
    /// Deterministic derived stats implementation.
    /// Uses only stable inputs (parts, connections, transforms, materials, quality).
    /// </summary>
    public sealed class DerivedStatsService : IDerivedStatsService
    {
        private readonly IMaterialAggregationService _materials;

        public DerivedStatsService(IMaterialAggregationService materials)
        {
            _materials = materials;
        }

        public ItemDerivedStats ComputeItem(ItemInstance item, ICreatureStats? wielder, IDefinitionStore defs)
        {
            // ── Aggregate MQ/AQ (mass-weighted average) ────────────────
            var limits = defs.Limits;
            double mqWeightedSum = 0.0, aqWeightedSum = 0.0, qualityMassSum = 0.0;

            var physicalCatalogue = item.Parts.Values.Any(p=>PhysicalItemMeasurements.TryGetScale(p,defs,out _));

            // Compute per-part mass and COM
            var partMass = new Dictionary<EntityId, double>();
            double totalMass = 0.0;
            double sumX = 0.0, sumY = 0.0;

            foreach (var p in item.Parts.Values.OrderBy(p => p.PartId.Value))
            {
                var m = ComputePartMass(p, defs);
                partMass[p.PartId] = m;
                totalMass += m;
                sumX += p.Transform.X * m;
                sumY += p.Transform.Y * m;
                mqWeightedSum += p.MQ * m;
                aqWeightedSum += p.AQ * m;
                qualityMassSum += m;
            }

            if (totalMass <= 0.0) totalMass = 1e-9;

            var avgMQ = qualityMassSum > 0 ? mqWeightedSum / qualityMassSum : 0.0;
            var avgAQ = qualityMassSum > 0 ? aqWeightedSum / qualityMassSum : 0.0;
            var mqNorm = avgMQ / Math.Max(1.0, limits.MQMax); // 0..1
            var aqNorm = avgAQ / Math.Max(1.0, limits.AQMax); // 0..1

            // Diminishing returns: modifier = cap * (1 - e^(-quality * scaleFactor))
            // scaleFactor chosen so that quality=1.0 (max) yields ~86% of cap
            const double scale = 2.0;

            // MQ-derived modifiers (strength, durability, conductivity already in MaterialAggregation;
            // density reduction applies at derived level too)
            // Physical catalogue mass is conserved. Quality still modifies handling,
            // durability and damage, but no longer silently removes physical material.
            var mqDensityReduction = physicalCatalogue ? 0 : limits.MaxDensityReductionFromMQ * DiminishingReturns(mqNorm, scale);

            // AQ-derived modifiers
            var aqHandlingReduction = limits.MaxHandlingDemandReductionFromAQ * DiminishingReturns(aqNorm, scale);
            var aqEdgePrecisionBonus = limits.MaxEdgePrecisionBonusFromAQ * DiminishingReturns(aqNorm, scale);

            // Apply MQ density reduction to total mass
            totalMass *= (1.0 - mqDensityReduction);
            if (totalMass <= 0.0) totalMass = 1e-9;

            var comX = sumX / (totalMass / (1.0 - mqDensityReduction)); // Use original mass for COM
            var comY = sumY / (totalMass / (1.0 - mqDensityReduction));

            // Rotational inertia about COM (approx)
            double inertia = 0.0;
            double maxRadius = 0.0;
            foreach (var p in item.Parts.Values)
            {
                var dx = p.Transform.X - comX;
                var dy = p.Transform.Y - comY;
                var r2 = dx * dx + dy * dy;
                var m = partMass[p.PartId];
                inertia += m * r2;
                maxRadius = Math.Max(maxRadius, Math.Sqrt(r2));
            }

            // Complexity: bounded and deterministic
            var cycles = CountCyclesApprox(item);
            var complexity = Math.Clamp(
                item.Parts.Count
                + item.Connections.Count
                + (cycles * 5),
                0,
                10_000);

            // Handling demand: mass * leverage-ish * complexity factor, then AQ reduction
            // Normalize maxRadius from pixel-space (~50-200) to a sane 0-3 range
            var leverage = Math.Max(0.25, maxRadius / 100.0);
            var complexityFactor = 1.0 + (complexity / 100.0);
            var handling = totalMass * leverage * complexityFactor;
            handling *= (1.0 - aqHandlingReduction); // AQ makes weapons easier to handle
            handling = Math.Max(1e-6, handling);

            // Damage potential (heuristic until you wire in real contact-point/edge tagging):
            // edgeMass is inferred by part id name tokens; otherwise fallback portion of mass.
            var edgeMass = InferEdgeMass(item, defs, partMass);
            var damagePotential = edgeMass + (totalMass * leverage);
            damagePotential *= (1.0 + aqEdgePrecisionBonus); // AQ precision bonus to damage

            // Attack speed factor relative to wielder strength (smooth)
            var strength = wielder?.Strength ?? 50.0;
            var handlingRatio = strength / Math.Max(1e-9, handling);
            // allow >1 for fast/light weapons, clamp for sanity
            var atkSpeedFactor = Clamp(0.05, 2.5, 0.25 + (handlingRatio * 1.25));

            // Magic-dependent: placeholder until full magic energy flow is wired (set false by default)
            var isMagicDependent = false;

            // Estimated drains: placeholder; true values come from magic engine later.
            var estDrainPerHit = 0.0;
            var estPassiveDrainPerMin = 0.0;

            // Instability risk indicator: rough proxy from complexity and mass
            var instab = (int)Math.Clamp((complexity / 10) + (totalMass / 5), 0, limits.InstabilityMax);

            // Overall condition: weighted average of per-part durability
            var overallCondition = ComputeOverallCondition(item);
            var conditionLabel = IDurabilityService.ConditionLabel(overallCondition);

            // ── Per-part combat profiles and weapon reach ───────────────
            var perPartProfiles = ComputePerPartCombatProfiles(item, defs, partMass, strength, leverage, aqEdgePrecisionBonus);

            // Weapon reach: sum of all part heights (pixel-space) / 50.0 to get tiles.
            // Only non-augment parts contribute to physical reach.
            double reachPixels = 0.0;
            foreach (var p in item.Parts.Values)
            {
                if (defs.TryGetPart(p.DefinitionId, out var rPartDef) && rPartDef.Category != PartCategory.Augment)
                    reachPixels += p.Height;
            }
            var weaponReachTiles = physicalCatalogue
                ? PhysicalItemMeasurements.Reach(item,defs) + (wielder is CreatureEntity creature && creature.CollisionRadius>0
                    ? Math.Clamp(creature.CollisionRadius,.01f,.49f) : .35f)
                : reachPixels / 50.0;

            return new ItemDerivedStats(
                TotalMass: totalMass,
                CenterOfMassX: comX,
                CenterOfMassY: comY,
                RotationalInertia: inertia,
                ComplexityScore: complexity,
                HandlingDemand: handling,
                IsMagicDependent: isMagicDependent,
                DamagePotential: damagePotential,
                AttackSpeedFactor: atkSpeedFactor,
                EstimatedLifeforceDrainPerHit: estDrainPerHit,
                EstimatedPassiveDrainPerMinute: estPassiveDrainPerMin,
                InstabilityRiskIndicator: instab,
                OverallCondition01: overallCondition,
                ConditionLabel: conditionLabel,
                WeaponReachTiles: weaponReachTiles,
                DamagePotentialByPart: perPartProfiles
            );
        }

        /// <summary>
        /// Diminishing returns curve: cap × (1 - e^(-normalizedInput × scale)).
        /// At normalizedInput=1.0, scale=2.0 → ~86% of cap.
        /// </summary>
        private static double DiminishingReturns(double normalizedInput, double scale)
        {
            return 1.0 - Math.Exp(-normalizedInput * scale);
        }

        public EncumbranceDerived ComputeEncumbrance(
            ICreatureStats character,
            IEnumerable<ItemInstance> resolvedItems,
            IDefinitionStore defs)
        {
            // Compute carried mass based on item derived mass.
            var items = resolvedItems?.ToList() ?? new List<ItemInstance>();
            double mass = 0.0;

            foreach (var it in items)
                mass += ComputeItem(it, character, defs).TotalMass;

            var totalCarried = character.CurrentCarryMass + mass;
            var cap = Math.Max(1e-9, character.MaxCarryMass);

            var ratio = totalCarried / cap;

            // Multipliers: simple curve. Ratios above 1 crush movement.
            var moveMul = Clamp(0.05, 1.0, 1.0 / (1.0 + (ratio * ratio)));
            var staminaMul = Clamp(0.10, 1.0, 1.0 / (1.0 + ratio));
            var lifeforceMul = Clamp(0.25, 1.0, 1.0 / (1.0 + (ratio * 0.75)));

            return new EncumbranceDerived(
                TotalCarriedMass: totalCarried,
                CarryCapacity: cap,
                EncumbranceRatio: ratio,
                MovementSpeedMultiplier: moveMul,
                StaminaRegenMultiplier: staminaMul,
                LifeforceRegenMultiplier: lifeforceMul
            );
        }

        private double ComputePartMass(ItemPartComponent part, IDefinitionStore defs)
        {
            if(PhysicalItemMeasurements.TryGetScale(part,defs,out var physicalScale))
                return PhysicalItemMeasurements.Mass(part,physicalScale,defs.GetMaterial(part.MaterialId));

            // If the part has a density resolver set, use PhysicalBase.Mass directly (W×H×D × density).
            if (part.HasDensityResolver)
                return Math.Min(part.Mass, defs.Limits.MaxItemMass);

            // Fallback: effective material props from aggregation service, then scale proxy (for parts
            // that were created before density resolver was wired in).
            var agg = _materials.AggregateForPart(part, additionalChunks: null, defs);
            var sx = Math.Abs(part.Transform.ScaleX);
            var sy = Math.Abs(part.Transform.ScaleY);
            var sizeProxy = Math.Max(1e-6, sx * sy);
            var mass = agg.Effective.Density * sizeProxy;
            return Math.Min(mass, defs.Limits.MaxItemMass);
        }

        private static double InferEdgeMass(ItemInstance item, IDefinitionStore defs, Dictionary<EntityId, double> partMass)
        {
            double edge = 0.0;
            foreach (var p in item.Parts.Values)
            {
                var id = p.DefinitionId.Value;
                if (ContainsAny(id, "blade", "edge", "head", "spike", "axe", "hammer", "mace"))
                    edge += partMass[p.PartId];
            }

            if (edge <= 0.0)
                edge = partMass.Values.Sum() * 0.35; // conservative default

            return edge;
        }

        private static bool ContainsAny(string s, params string[] tokens)
        {
            foreach (var t in tokens)
                if (s.Contains(t, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        /// <summary>
        /// Computes per-part combat profiles: damage, surface hardness, and damage type.
        /// Damage formula per part: partMass * leverage * strengthScaling * (1 + aqBonus).
        /// Surface hardness comes from the part's material StructuralStrength.
        /// Damage type comes from the PartDef's CombatDamageType tag.
        /// </summary>
        private Dictionary<EntityId, PartCombatProfile> ComputePerPartCombatProfiles(
            ItemInstance item,
            IDefinitionStore defs,
            Dictionary<EntityId, double> partMass,
            double wielderStrength,
            double leverage,
            double aqEdgePrecisionBonus)
        {
            var result = new Dictionary<EntityId, PartCombatProfile>();

            foreach (var part in item.Parts.Values.OrderBy(p => p.PartId.Value))
            {
                if (!defs.TryGetPart(part.DefinitionId, out var partDef))
                    continue;

                // Augments do not have a combat profile (they are never contact parts).
                if (partDef.Category == PartCategory.Augment)
                    continue;

                var mass = partMass.TryGetValue(part.PartId, out var m) ? m : 0.0;

                // Strength scaling: effective strength = wielderStrength * BloodStrengthMultiplier (already in caller scope as raw strength).
                // Per-part damage = mass * leverage * (strength / 50.0) * (1 + aqBonus)
                // The (strength / 50.0) normalization centers around a 50-strength baseline.
                var strengthFactor = wielderStrength / 50.0;
                var partDamage = mass * leverage * strengthFactor * (1.0 + aqEdgePrecisionBonus);

                // Surface hardness from material StructuralStrength.
                var agg = _materials.AggregateForPart(part, additionalChunks: null, defs);
                var surfaceHardness = agg.Effective.StructuralStrength;

                result[part.PartId] = new PartCombatProfile(
                    Damage: partDamage,
                    SurfaceHardness: surfaceHardness,
                    DamageType: partDef.CombatDamageType);
            }

            return result;
        }

        private static int CountCyclesApprox(ItemInstance item)
        {
            // We use undirected cycle count for major links as a stable approximation.
            var majorEdges = item.Connections.Count(c => c.AnchorKind == AnchorKind.Major);
            if (majorEdges == 0) return 0;

            // Quick: E - V + C. Use all parts as nodes; approximate components as 1 if any major edge exists.
            // For accurate, you can swap to AssemblyGraphUtils.CountUndirectedCyclesMajor(item) (in Crafting namespace).
            var v = item.Parts.Count;
            var e = majorEdges;
            var c = 1;
            var cycles = e - v + c;
            return Math.Max(0, cycles);
        }

        /// <summary>Canonical overall condition shared by derived statistics and lightweight status views.</summary>
        public static double ComputeOverallCondition(ItemInstance item)
        {
            if (item.Parts.Count == 0) return 0.0;

            double weightedSum = 0.0;
            double totalWeight = 0.0;

            foreach (var part in item.Parts.Values)
            {
                var weight = 1.0; // uniform weight; refine once PartCategory is on PartInstance
                weightedSum += part.Durability.Current01 * weight;
                totalWeight += weight;
            }

            return totalWeight > 0 ? weightedSum / totalWeight : 0.0;
        }

        private static double Clamp(double min, double max, double v) => Math.Max(min, Math.Min(max, v));
    }
}

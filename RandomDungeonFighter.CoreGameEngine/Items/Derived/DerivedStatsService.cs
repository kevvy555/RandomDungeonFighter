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
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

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

            var rawTotalMass = totalMass;

            var avgMQ = qualityMassSum > 0 ? mqWeightedSum / qualityMassSum : 0.0;
            var avgAQ = qualityMassSum > 0 ? aqWeightedSum / qualityMassSum : 0.0;
            var mqNorm = avgMQ / Math.Max(1.0, limits.MQMax); // 0..1
            var aqNorm = avgAQ / Math.Max(1.0, limits.AQMax); // 0..1

            // Diminishing returns: modifier = cap * (1 - e^(-quality * scaleFactor))
            // scaleFactor chosen so that quality=1.0 (max) yields ~86% of cap
            const double scale = 2.0;

            // MQ-derived modifiers (strength, durability, conductivity already in MaterialAggregation;
            // density reduction applies at derived level too)
            var mqDensityReduction = limits.MaxDensityReductionFromMQ * DiminishingReturns(mqNorm, scale);

            // AQ-derived modifiers
            var aqHandlingReduction = limits.MaxHandlingDemandReductionFromAQ * DiminishingReturns(aqNorm, scale);
            var aqEdgePrecisionBonus = limits.MaxEdgePrecisionBonusFromAQ * DiminishingReturns(aqNorm, scale);

            // Apply MQ density reduction uniformly to effective assembly mass (swing weight, damage scaling).
            var massScaleFromMq = 1.0 - mqDensityReduction;
            totalMass *= massScaleFromMq;
            if (totalMass <= 0.0) totalMass = 1e-9;

            // Centre of mass uses pre-MQ physical masses so MQ cannot skew geometry when it only lightens bulk.
            var comDenominator = rawTotalMass > 1e-9 ? rawTotalMass : totalMass;
            var comX = sumX / comDenominator;
            var comY = sumY / comDenominator;

            // Rotational inertia about COM (approx): apply the same MQ mass scale to every part contribution.
            var inertiaMassScale = rawTotalMass > 1e-9 ? totalMass / rawTotalMass : 1.0;
            double inertia = 0.0;
            double maxRadius = 0.0;
            foreach (var p in item.Parts.Values)
            {
                var dx = p.Transform.X - comX;
                var dy = p.Transform.Y - comY;
                var r2 = dx * dx + dy * dy;
                var m = partMass[p.PartId] * inertiaMassScale;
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

            // Handling demand uses sqrt(mass * leverage) so SI kg scales stay comparable to Strength
            // in hit and swing pipelines (Strength / HandlingDemand ratios stay in a playable band).
            var leverage = Math.Max(0.25, maxRadius);
            var complexityFactor = 1.0 + (complexity / 100.0);
            var dynamicLoad = Math.Sqrt(Math.Max(1e-9, totalMass * leverage));
            const double handlingDemandSqrtScale = 2.35;
            var handling = dynamicLoad * complexityFactor * handlingDemandSqrtScale;
            handling *= (1.0 - aqHandlingReduction); // AQ makes weapons easier to handle
            handling = Math.Max(1e-6, handling);

            // Damage potential: edge mass stays linear; bulk contribution uses sqrt(mass * leverage)
            // so very heavy weapons do not linearly outscale lighter weapons while still feeling heavy.
            var edgeMass = InferEdgeMass(item, defs, partMass);
            const double bulkDamageSqrtScale = 5.75;
            var bulkDamage = Math.Sqrt(Math.Max(0.0, totalMass * leverage)) * bulkDamageSqrtScale;
            var damagePotential = edgeMass + bulkDamage;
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

            // Instability risk indicator: rough proxy from complexity and mass (SI kg).
            const double instabilityMassDivisorKg = 380.0;
            var instab = (int)Math.Clamp(
                (complexity / 10) + (totalMass / instabilityMassDivisorKg),
                0,
                limits.InstabilityMax);

            // Overall condition: weighted average of per-part durability
            var overallCondition = ComputeOverallCondition(item);
            var conditionLabel = IDurabilityService.ConditionLabel(overallCondition);

            // ── Per-part combat profiles and weapon reach ───────────────
            var perPartProfiles = ComputePerPartCombatProfiles(item, defs, partMass, strength, leverage, aqEdgePrecisionBonus);

            // Weapon reach: sum of all part heights (metres) / metres-per-world-tile.
            // Only non-augment parts contribute to physical reach.
            double reachMetres = 0.0;
            foreach (var p in item.Parts.Values)
            {
                if (defs.TryGetPart(p.DefinitionId, out var rPartDef) && rPartDef.Category != PartCategory.Augment)
                    reachMetres += p.Height;
            }
            var weaponReachTiles = reachMetres / WorldLayoutConstants.DefinitionMetresPerWorldTile;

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
            // If the part has a density resolver set, use PhysicalBase.Mass directly (W x H x D x density).
            if (part.HasDensityResolver)
                return Math.Min(part.Mass, defs.Limits.MaxItemMass);

            // Fallback: effective material density from aggregation x part volume (m3). Same contract as PhysicalBase.
            var agg = _materials.AggregateForPart(part, additionalChunks: null, defs);
            var density = agg.Effective.Density;
            var volume = part.Volume;
            if (volume <= 1e-12)
            {
                var sx = Math.Abs(part.Transform.ScaleX);
                var sy = Math.Abs(part.Transform.ScaleY);
                var sz = Math.Abs(part.Transform.ScaleZ);
                var w = Math.Max(1e-9, part.Width * sx);
                var h = Math.Max(1e-9, part.Height * sy);
                var d = Math.Max(1e-9, part.Depth * sz);
                volume = w * h * d;
            }

            var mass = density * Math.Max(1e-12, volume);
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
        /// Damage formula per part: sqrt(partMass * leverage) * strengthScaling * (1 + aqBonus) * bulk scale.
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

                // Strength scaling: centers on a 50-strength baseline. Bulk term uses sqrt(mass * leverage)
                // so per-part damage stays in band with aggregate DamagePotential under SI masses.
                var strengthFactor = wielderStrength / 50.0;
                const double bulkDamageSqrtScale = 5.75;
                var bulk = Math.Sqrt(Math.Max(0.0, mass * leverage));
                var partDamage = bulk * strengthFactor * (1.0 + aqEdgePrecisionBonus) * bulkDamageSqrtScale;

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

        private static double ComputeOverallCondition(ItemInstance item)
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

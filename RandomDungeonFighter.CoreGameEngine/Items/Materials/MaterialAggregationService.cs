using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Items.Materials
{
    /// <summary>
    /// A single effective material profile per part, built from:
    /// - Primary material (dominant)
    /// - Optional additional resource chunks (minor weighted influence)
    /// - Quality modifiers (MQ/AQ) using diminishing returns and HardLimits caps
    /// 
    /// Deterministic, data-driven, and bounded.
    /// </summary>
    public sealed class MaterialAggregationService : IMaterialAggregationService
    {
        public AggregatedMaterialResult AggregateForPart(
            ItemPartComponent part,
            IReadOnlyList<ResourceChunkEntity>? additionalChunks,
            IDefinitionStore defs)
        {
            var primary = defs.GetMaterial(part.MaterialId);
            var baseProps = primary.BaseProps;

            var blended = BlendChunks(baseProps, additionalChunks, defs);
            var effective = ApplyQuality(blended, part.MQ, part.AQ, defs.Limits);
            effective = ApplyDurabilityScaling(effective, part.Durability.Current01);

            return new AggregatedMaterialResult(primary.Id, effective);
        }

        public AggregatedMaterialResult AggregateForChunkProcessing(
            IReadOnlyList<ResourceChunkEntity> inputs,
            DefinitionId outputMaterialId,
            IDefinitionStore defs)
        {
            var output = defs.GetMaterial(outputMaterialId);
            var blended = BlendChunks(output.BaseProps, inputs, defs);
            // No MQ/AQ in raw processing
            var effective = ApplyQuality(blended, 50, 0, defs.Limits);

            return new AggregatedMaterialResult(output.Id, effective);
        }

        private static MaterialProps BlendChunks(MaterialProps primary, IReadOnlyList<ResourceChunkEntity>? additional, IDefinitionStore defs)
        {
            if (additional is null || additional.Count == 0)
                return primary;

            double totalMass = additional.Sum(a => Math.Max(0.0, a.Mass));
            if (totalMass <= 0)
                return primary;

            var influence = Math.Min(0.35, totalMass / (totalMass + 10.0));

            var addProps = new MaterialProps(0,0,0,0,0,0,0,0);
            foreach (var a in additional.Where(x => x.Mass > 0).OrderBy(x => x.MaterialId.Value, StringComparer.Ordinal))
            {
                var m = defs.GetMaterial(a.MaterialId);
                var w = a.Mass / totalMass;

                addProps = new MaterialProps(
                    addProps.Density + m.BaseProps.Density * w,
                    addProps.StructuralStrength + m.BaseProps.StructuralStrength * w,
                    addProps.Durability + m.BaseProps.Durability * w,
                    addProps.Flexibility + m.BaseProps.Flexibility * w,
                    addProps.MagicalAffinity + m.BaseProps.MagicalAffinity * w,
                    addProps.MagicalConductivity + m.BaseProps.MagicalConductivity * w,
                    addProps.Stability + m.BaseProps.Stability * w,
                    addProps.InherentEssence + m.BaseProps.InherentEssence * w
                );
            }

            return new MaterialProps(
                Lerp(primary.Density, addProps.Density, influence),
                Lerp(primary.StructuralStrength, addProps.StructuralStrength, influence),
                Lerp(primary.Durability, addProps.Durability, influence),
                Lerp(primary.Flexibility, addProps.Flexibility, influence),
                Lerp(primary.MagicalAffinity, addProps.MagicalAffinity, influence),
                Lerp(primary.MagicalConductivity, addProps.MagicalConductivity, influence),
                Lerp(primary.Stability, addProps.Stability, influence),
                Lerp(primary.InherentEssence, addProps.InherentEssence, influence)
            );
        }

        private static EffectiveMaterialProps ApplyQuality(MaterialProps props, int mq, int aq, HardLimitsDef limits)
        {
            // Clamp quality inputs
            mq = Math.Clamp(mq, limits.MQMin, limits.MQMax);
            aq = Math.Clamp(aq, limits.AQMin, limits.AQMax);

            // Normalize 0..1 based on limits range (avoid divide by zero)
            var mqNorm = Normalize(mq, limits.MQMin, limits.MQMax);
            var aqNorm = Normalize(aq, limits.AQMin, limits.AQMax);

            // Diminishing returns: sqrt curve
            var mqD = Math.Sqrt(mqNorm);
            var aqD = Math.Sqrt(aqNorm);

            // MQ impacts: strength/durability/conductivity up, density down
            var strengthMul = 1.0 + mqD * (limits.MaxStrengthMultiplierFromMQ - 1.0);
            var durMul      = 1.0 + mqD * (limits.MaxDurabilityMultiplierFromMQ - 1.0);
            var condMul     = 1.0 + mqD * (limits.MaxConductivityMultiplierFromMQ - 1.0);
            var densityMul  = 1.0 - mqD * Math.Clamp(limits.MaxDensityReductionFromMQ, 0.0, 0.95);

            // AQ impacts: mostly "assembly quality" -> minor reinforcement/handling benefits elsewhere.
            // For material props, we give a small bonus to flexibility + magical affinity as a proxy (bounded).
            var flexMul = 1.0 + aqD * 0.10; // kept small; true AQ effects should be applied in derived/stress systems
            var affMul  = 1.0 + aqD * 0.10;

            // Stability and InherentEssence are not affected by MQ/AQ in this aggregation context
            // They are intrinsic to the material and modified only through Stage 1 processing
            return new EffectiveMaterialProps(
                Density: props.Density * densityMul,
                StructuralStrength: props.StructuralStrength * strengthMul,
                Durability: props.Durability * durMul,
                Flexibility: props.Flexibility * flexMul,
                MagicalAffinity: props.MagicalAffinity * affMul,
                MagicalConductivity: props.MagicalConductivity * condMul,
                Stability: props.Stability,
                InherentEssence: props.InherentEssence
            );
        }

        /// <summary>
        /// Scales physical material properties by the part's durability effectiveness factor.
        /// Degraded parts produce weaker effective properties, which naturally reduces
        /// joint tolerance, damage potential, and all downstream derived stats.
        /// Magical properties (affinity, conductivity) are not reduced — magic doesn't wear.
        /// </summary>
        private static EffectiveMaterialProps ApplyDurabilityScaling(EffectiveMaterialProps props, double durability01)
        {
            var factor = IDurabilityService.EffectivenessFactor(durability01);
            if (factor >= 1.0)
                return props;

            return props with
            {
                StructuralStrength = props.StructuralStrength * factor,
                Durability = props.Durability * factor,
                Flexibility = props.Flexibility * factor
            };
        }

        private static double Normalize(int value, int min, int max)
        {
            if (max <= min) return 0.0;
            return Math.Clamp((value - min) / (double)(max - min), 0.0, 1.0);
        }

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Materials
{
    /// <summary>
    /// Option E (pragmatic): A single effective material profile per part, built from:
    /// - Primary material (dominant)
    /// - Optional additional materials (minor weighted influence)
    /// - Quality modifiers (MQ/AQ) using diminishing returns and HardLimits caps
    /// 
    /// Deterministic, data-driven, and bounded.
    /// </summary>
    public sealed class MaterialAggregationService : IMaterialAggregationService
    {
        public AggregatedMaterialResult AggregateForPart(
            PartInstance part,
            IReadOnlyList<MaterialStack>? additionalMaterials,
            IDefinitionStore defs)
        {
            var primary = defs.GetMaterial(part.MaterialId);
            var baseProps = primary.BaseProps;

            // Blend in additional materials (minor influence)
            var blended = Blend(baseProps, additionalMaterials, defs);

            // Apply quality modifiers (bounded by limits)
            var effective = ApplyQuality(blended, part.MQ, part.AQ, defs.Limits);

            return new AggregatedMaterialResult(primary.Id, effective);
        }

        public AggregatedMaterialResult AggregateForMaterialProcessing(
            IReadOnlyList<MaterialStack> inputs,
            DefinitionId outputMaterialId,
            int outputMQ,
            IDefinitionStore defs)
        {
            var output = defs.GetMaterial(outputMaterialId);

            // Treat "output base" as output material, inputs as contributors (refining/alloying)
            var blended = Blend(output.BaseProps, inputs, defs);

            // No AQ in raw processing; AQ=0
            var effective = ApplyQuality(blended, outputMQ, 0, defs.Limits);

            return new AggregatedMaterialResult(output.Id, effective);
        }

        private static MaterialProps Blend(MaterialProps primary, IReadOnlyList<MaterialStack>? additional, IDefinitionStore defs)
        {
            if (additional is null || additional.Count == 0)
                return primary;

            // Weight additional materials at max 35% influence overall to keep primary meaningful (bounded)
            double totalAdd = additional.Sum(a => Math.Max(0.0, a.Quantity));
            if (totalAdd <= 0)
                return primary;

            var influence = Math.Min(0.35, totalAdd / (totalAdd + 10.0)); // diminishing contribution, deterministic

            // Compute weighted average of additional props
            var addProps = new MaterialProps(0,0,0,0,0,0,0,0);
            foreach (var a in additional.Where(x => x.Quantity > 0).OrderBy(x => x.MaterialId.Value, StringComparer.Ordinal))
            {
                var m = defs.GetMaterial(a.MaterialId);
                var w = a.Quantity / totalAdd;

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

            // Blend primary with additional average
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

        private static double Normalize(int value, int min, int max)
        {
            if (max <= min) return 0.0;
            return Math.Clamp((value - min) / (double)(max - min), 0.0, 1.0);
        }

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    }
}

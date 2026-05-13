using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Interfaces;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;

namespace RandomDungeonFighter.CoreGameEngine.Items.Processing.Services
{
    /// <summary>
    /// Implementation of Stage 1 Material Processing.
    /// Handles deterministic processing + optional magic augmentation layer.
    /// </summary>
    public sealed class Stage1ProcessingService : IStage1ProcessingService
    {
        private readonly Random _defaultRandom = new();

        public Stage1ProcessResult Process(Stage1ProcessRequest request, IDefinitionStore defs)
        {
            if (defs == null)
                throw new ArgumentNullException(nameof(defs), "DefinitionStore cannot be null");

            if (request.Inputs == null || request.Inputs.Count == 0)
                return new Stage1ProcessResult(
                    Outcome: ProcessOutcome.FailedInputPreserved,
                    WarningMessages: new[] { "Request contains no inputs" });

            if (!request.CombineOutputs)
            {
                // Single-item mode: process only the first input
                return ProcessSingle(request, request.FirstInput, defs);
            }

            // Combine mode: process every input individually, then merge outputs
            var primaryOutputs   = new List<MaterialInstance>();
            var wasteOutputs     = new List<MaterialInstance>();
            var byproductOutputs = new List<MaterialInstance>();
            Stage1ProcessResult lastResult = null;

            foreach (var input in request.Inputs)
            {
                var result = ProcessSingle(request, input, defs);
                lastResult = result;

                if (result.PrimaryOutput != null)   primaryOutputs.Add(result.PrimaryOutput);
                if (result.WasteOutput != null)      wasteOutputs.Add(result.WasteOutput);
                if (result.ByproductOutput != null)  byproductOutputs.Add(result.ByproductOutput);
            }

            var combinedPrimary   = MergeOutputGroup(primaryOutputs);
            var combinedWaste     = MergeOutputGroup(wasteOutputs);
            var combinedByproduct = MergeOutputGroup(byproductOutputs);

            var outcome = combinedPrimary != null
                ? ProcessOutcome.Success
                : (lastResult?.Outcome ?? ProcessOutcome.FailedInputPreserved);

            return new Stage1ProcessResult(
                Outcome: outcome,
                PrimaryOutput: combinedPrimary,
                WasteOutput: combinedWaste,
                ByproductOutput: combinedByproduct,
                WarningMessages: lastResult?.WarningMessages,
                Events: lastResult?.Events,
                Metrics: lastResult?.Metrics);
        }

        /// <summary>Processes a single <paramref name="input"/> using the shared request settings.</summary>
        private Stage1ProcessResult ProcessSingle(Stage1ProcessRequest request, MaterialInstance input, IDefinitionStore defs)
        {
            var validation = ValidateRequest(request, defs, input);
            if (!validation.IsValid)
            {
                return new Stage1ProcessResult(
                    Outcome: ProcessOutcome.FailedInputPreserved,
                    WarningMessages: new[] { validation.ErrorMessage ?? "Unknown error" });
            }

            var recipe = GetRecipe(request.RecipeId, defs);
            if (recipe == null)
            {
                return new Stage1ProcessResult(
                    Outcome: ProcessOutcome.FailedInputPreserved,
                    WarningMessages: new[] { "Recipe not found" });
            }

            var magicParams = GetMagicParams(request.StationId, recipe, defs);
            var random = request.RandomSeed.HasValue ? new Random(request.RandomSeed.Value) : _defaultRandom;

            if (request.MagicAugmentationAmount > 0)
            {
                var catastrophicRisk = magicParams.ComputeCatastrophicRisk(request.MagicAugmentationAmount);
                if (random.NextDouble() < catastrophicRisk)
                    return CreateCatastrophicResult(input, catastrophicRisk);
            }

            return recipe.ProcessType switch
            {
                ProcessType.Mechanical    => ProcessMechanical(request, input, recipe, magicParams, random),
                ProcessType.Thermal       => ProcessThermal(request, input, recipe, magicParams, random),
                ProcessType.Purification  => ProcessPurification(request, input, recipe, magicParams, random),
                ProcessType.Stabilisation => ProcessStabilisation(request, input, recipe, magicParams, random),
                ProcessType.Extraction    => ProcessExtraction(request, input, recipe, defs),
                _ => new Stage1ProcessResult(
                    Outcome: ProcessOutcome.FailedInputPreserved,
                    WarningMessages: new[] { "Unknown process type" })
            };
        }

        public Stage1ValidationResult ValidateRequest(Stage1ProcessRequest request, IDefinitionStore defs)
            => ValidateRequest(request, defs, request.FirstInput);

        private Stage1ValidationResult ValidateRequest(Stage1ProcessRequest request, IDefinitionStore defs, MaterialInstance input)
        {
            if (defs == null)
                return Stage1ValidationResult.Error("DefinitionStore is null");

            if (input == null)
                return Stage1ValidationResult.Error("Request contains no inputs");

            // Basic input validation
            if (!input.IsValidPurity)
                return Stage1ValidationResult.Error("Invalid input purity (must be 0..1)");

            if (input.IsValidWarpedSeverity == false)
                return Stage1ValidationResult.Error("Invalid warped severity (must be 0..1 if present)");

            if (input.MassKg <= 0)
                return Stage1ValidationResult.Error("Input mass must be positive");

            // Get recipe
            var recipe = GetRecipe(request.RecipeId, defs);
            if (recipe == null)
                return Stage1ValidationResult.Error($"Recipe {request.RecipeId.Value} not found");

            if (!recipe.IsValid)
                return Stage1ValidationResult.Error("Recipe configuration is invalid");

            // Check material compatibility
            if (recipe.InputMaterialId != input.MaterialId)
                return Stage1ValidationResult.Error($"Recipe requires {recipe.InputMaterialId.Value}, but input is {input.MaterialId.Value}");

            if (recipe.RequiredInputState != input.State)
                return Stage1ValidationResult.Error($"Recipe requires {recipe.RequiredInputState} state, but input is {input.State}");

            // Check processed tier requirement
            if (input.ProcessedTier < recipe.MinProcessedTier)
                return Stage1ValidationResult.Error($"Recipe requires ProcessedTier >= {recipe.MinProcessedTier}, but input is Tier {input.ProcessedTier}");

            // Process-specific validations
            switch (recipe.ProcessType)
            {
                case ProcessType.Mechanical:
                    if (!request.ForceSetting.HasValue)
                        return Stage1ValidationResult.Error("Mechanical processing requires ForceSetting");
                    break;

                case ProcessType.Thermal:
                case ProcessType.Purification:
                    if (!request.HeatSetting.HasValue)
                        return Stage1ValidationResult.Error($"{recipe.ProcessType} requires HeatSetting");
                    break;

                case ProcessType.Extraction:
                    if (request.MagicAugmentationAmount > 0)
                        return Stage1ValidationResult.Warning("Magic augmentation is not supported for Extraction (will be ignored)");
                    break;
            }

            return Stage1ValidationResult.Valid;
        }

        public ProcessingMetrics? PredictOutcome(Stage1ProcessRequest request, IDefinitionStore defs)
        {
            if (defs == null)
                return null;

            // Cannot predict magic-augmented outcomes (randomness)
            if (request.MagicAugmentationAmount > 0)
                return null;

            var recipe = GetRecipe(request.RecipeId, defs);
            if (recipe == null)
                return null;

            // Predict deterministic outcome using the first input
            return recipe.ProcessType switch
            {
                ProcessType.Mechanical    => PredictMechanical(request, recipe),
                ProcessType.Thermal       => PredictThermal(request, recipe),
                ProcessType.Purification  => PredictPurification(request, recipe),
                ProcessType.Stabilisation => PredictStabilisation(),
                ProcessType.Extraction    => PredictExtraction(request, recipe),
                _ => null
            };
        }

        #region Mechanical Processing

        private Stage1ProcessResult ProcessMechanical(
            Stage1ProcessRequest request,
            MaterialInstance input,
            ProcessingRecipeDef recipe,
            MagicAugmentationParams magicParams,
            Random random)
        {
            var force = request.ForceSetting!.Value;
            var threshold = recipe.MechanicalForceThreshold!.Value;

            // Magic augmentation can reduce threshold requirement
            var magicBenefit = magicParams.ComputeMagicBenefit(request.MagicAugmentationAmount);
            var effectiveThreshold = threshold * (1.0 - magicBenefit * 0.3); // Magic can reduce up to 30% of threshold

            // Check destabilisation
            if (request.MagicAugmentationAmount > 0 && CheckDestabilisation(input, magicParams, request.MagicAugmentationAmount, random))
            {
                return CreateWarpedResult(input, magicParams, request.MagicAugmentationAmount, random);
            }

            // Deterministic force check
            if (force < effectiveThreshold)
            {
                return new Stage1ProcessResult(
                    Outcome: ProcessOutcome.FailedInputPreserved,
                    WarningMessages: new[] { $"Insufficient force: {force:F1} < {effectiveThreshold:F1}" });
            }

            // Success: transform material
            var output = CreateOutput(input, recipe.PrimaryOutput, 1.0, 1.0);
            output = DistributeConservedVolumeSingle(input, output);

            return new Stage1ProcessResult(
                Outcome: ProcessOutcome.Success,
                PrimaryOutput: output,
                Metrics: ProcessingMetrics.Deterministic(1.0, 1.0));
        }

        private ProcessingMetrics PredictMechanical(Stage1ProcessRequest request, ProcessingRecipeDef recipe)
        {
            var force = request.ForceSetting!.Value;
            var threshold = recipe.MechanicalForceThreshold!.Value;
            var qualityFactor = force >= threshold ? 1.0 : 0.0;
            return ProcessingMetrics.Deterministic(qualityFactor, 1.0);
        }

        #endregion

        #region Thermal Processing

        private Stage1ProcessResult ProcessThermal(
            Stage1ProcessRequest request,
            MaterialInstance input,
            ProcessingRecipeDef recipe,
            MagicAugmentationParams magicParams,
            Random random)
        {
            var heat = request.HeatSetting!.Value;
            var window = recipe.HeatWindow!;

            // Check underheat
            if (window.IsUnderheat(heat))
            {
                return new Stage1ProcessResult(
                    Outcome: ProcessOutcome.FailedInputPreserved,
                    WarningMessages: new[] { $"Underheat: {heat:F1} < {window.H_min:F1} (input preserved)" });
            }

            // Check overheat
            if (window.IsOverheat(heat))
            {
                var waste = recipe.WasteOutput != null
                    ? CreateOutput(input, recipe.WasteOutput, 0.0, 1.0)
                    : null;
                if (waste != null)
                    waste = DistributeConservedVolumeSingle(input, waste);

                return new Stage1ProcessResult(
                    Outcome: ProcessOutcome.FailedInputRuined,
                    WasteOutput: waste,
                    WarningMessages: new[] { $"Overheat: {heat:F1} > {window.H_max:F1} (input ruined)" });
            }

            // In range - apply magic augmentation
            var (qualityFactor, yieldFactor, metrics) = ApplyMagicAugmentation(
                input,
                heat,
                window,
                magicParams,
                request.MagicAugmentationAmount,
                random);

            // Check destabilisation
            if (request.MagicAugmentationAmount > 0 && CheckDestabilisation(input, magicParams, request.MagicAugmentationAmount, random))
            {
                return CreateWarpedResult(input, magicParams, request.MagicAugmentationAmount, random);
            }

            // Create outputs
            // For Tier 0 smelting: the input's Yield drives how much primary vs waste is produced.
            // e.g. Yield = 0.60 → 60% of input becomes primary output, 40% becomes waste.
            // For higher-tier processing (purification, casting): use recipe QuantityMultiplier.
            var useYieldSplit = input.ProcessedTier == 0 && input.Yield < 1.0;

            MaterialInstance primaryOutput;
            MaterialInstance wasteOutput = null;

            if (useYieldSplit)
            {
                var primaryYieldFraction = input.Yield;
                primaryOutput = CreateOutput(input, recipe.PrimaryOutput, qualityFactor, yieldFactor,
                    overrideQuantityMultiplier: primaryYieldFraction,
                    resetYield: true);  // Yield consumed — output resets to 1.0
                wasteOutput = recipe.WasteOutput != null
                    ? CreateOutput(input, recipe.WasteOutput, 1.0, 1.0,
                        overrideQuantityMultiplier: 1.0 - primaryYieldFraction)
                    : null;
                (primaryOutput, wasteOutput) = DistributeConservedVolumePair(input, primaryOutput, wasteOutput);
            }
            else
            {
                primaryOutput = CreateOutput(input, recipe.PrimaryOutput, qualityFactor, yieldFactor);
                wasteOutput = recipe.WasteOutput != null
                    ? CreateOutput(input, recipe.WasteOutput, 1.0, 1.0)
                    : null;
                (primaryOutput, wasteOutput) = DistributeConservedVolumePair(input, primaryOutput, wasteOutput);
            }

            return new Stage1ProcessResult(
                Outcome: ProcessOutcome.Success,
                PrimaryOutput: primaryOutput,
                WasteOutput: wasteOutput,
                Metrics: metrics);
        }

        private ProcessingMetrics PredictThermal(Stage1ProcessRequest request, ProcessingRecipeDef recipe)
        {
            var heat = request.HeatSetting!.Value;
            var window = recipe.HeatWindow!;

            if (!window.IsInRange(heat))
                return ProcessingMetrics.Deterministic(0.0, 0.0, heat);

            var qualityFactor = window.ComputeQualityFactor(heat, request.FirstInput.EffectiveProps.Stability / 100.0);
            // Yield is 1.0 — recipe QuantityMultiplier drives quantity, not purity.
            var yieldFactor = 1.0;

            return ProcessingMetrics.Deterministic(qualityFactor, yieldFactor, heat);
        }

        #endregion

        #region Purification Processing

        private Stage1ProcessResult ProcessPurification(
            Stage1ProcessRequest request,
            MaterialInstance input,
            ProcessingRecipeDef recipe,
            MagicAugmentationParams magicParams,
            Random random)
        {
            // Purification uses same heat window logic as thermal
            return ProcessThermal(request, input, recipe, magicParams, random);
        }

        private ProcessingMetrics PredictPurification(Stage1ProcessRequest request, ProcessingRecipeDef recipe)
        {
            return PredictThermal(request, recipe);
        }

        #endregion

        #region Stabilisation Processing

        private Stage1ProcessResult ProcessStabilisation(
            Stage1ProcessRequest request,
            MaterialInstance input,
            ProcessingRecipeDef recipe,
            MagicAugmentationParams magicParams,
            Random random)
        {
            // Deterministic, safe process
            var stabilityIncrease = recipe.StabilityIncrease!.Value;

            // Create output with increased stability
            var newProps = input.EffectiveProps with
            {
                Stability = Math.Min(100.0, input.EffectiveProps.Stability + stabilityIncrease)
            };

            var output = input with
            {
                ProcessedTier = input.ProcessedTier + 1,
                Tags = input.Tags | ProcessingTag.Stabilized,
                EffectiveProps = newProps,
                MaterialId = recipe.PrimaryOutput.MaterialId
            };

            return new Stage1ProcessResult(
                Outcome: ProcessOutcome.Success,
                PrimaryOutput: output,
                Metrics: ProcessingMetrics.Deterministic(1.0, 1.0));
        }

        private ProcessingMetrics PredictStabilisation()
        {
            return ProcessingMetrics.Deterministic(1.0, 1.0);
        }

        #endregion

        #region Extraction Processing

        private Stage1ProcessResult ProcessExtraction(
            Stage1ProcessRequest request,
            MaterialInstance input,
            ProcessingRecipeDef recipe,
            IDefinitionStore defs)
        {
            // Deterministic, non-augmentable
            var extractionEff = recipe.ExtractionEfficiency!.Value;
            var essenceAmount = input.EffectiveProps.InherentEssence * extractionEff * input.MassKg;

            // Create energy output
            var energyOutput = new MaterialInstance(
                MaterialId: recipe.PrimaryOutput.MaterialId,
                State: MaterialState.Energy,
                MassKg: essenceAmount,
                Volume: 0.0,
                Purity: 1.0,
                ProcessedTier: 0,
                Tags: ProcessingTag.None,
                EffectiveProps: new ProcessedMaterialProps(0, 0, 0, 0, 0, 0, 0, essenceAmount));

            // Create drained output if specified
            MaterialInstance? drainedOutput = null;
            if (recipe.ByproductOutput != null)
            {
                var drainedProps = input.EffectiveProps with
                {
                    InherentEssence = Math.Max(0, input.EffectiveProps.InherentEssence * (1.0 - extractionEff))
                };

                drainedOutput = input with
                {
                    ProcessedTier = input.ProcessedTier + 1,
                    Tags = input.Tags | ProcessingTag.Drained,
                    EffectiveProps = drainedProps,
                    MaterialId = recipe.ByproductOutput.MaterialId
                };
            }

            (energyOutput, drainedOutput) = DistributeConservedVolumeExtraction(input, energyOutput, drainedOutput);

            return new Stage1ProcessResult(
                Outcome: ProcessOutcome.Success,
                PrimaryOutput: energyOutput,
                ByproductOutput: drainedOutput,
                Metrics: ProcessingMetrics.Deterministic(1.0, extractionEff));
        }

        private ProcessingMetrics PredictExtraction(Stage1ProcessRequest request, ProcessingRecipeDef recipe)
        {
            var extractionEff = recipe.ExtractionEfficiency!.Value;
            return ProcessingMetrics.Deterministic(1.0, extractionEff);
        }

        #endregion

        #region Magic Augmentation

        private (double qualityFactor, double yieldFactor, ProcessingMetrics metrics) ApplyMagicAugmentation(
            MaterialInstance input,
            double heat,
            HeatWindowDef window,
            MagicAugmentationParams magicParams,
            double magicAmount,
            Random random)
        {
            // Base deterministic factors
            var baseQuality = window.ComputeQualityFactor(heat, input.EffectiveProps.Stability / 100.0);
            // Purity affects output quality properties, not raw quantity.
            // The recipe's QuantityMultiplier is the sole quantity driver; yield starts at 1.0.
            var baseYield = 1.0;

            if (magicAmount <= 0)
            {
                return (baseQuality, baseYield, ProcessingMetrics.Deterministic(baseQuality, baseYield, heat));
            }

            // Compute magic benefit
            var magicBenefit = magicParams.ComputeMagicBenefit(magicAmount);
            var destabRisk = magicParams.ComputeDestabilisationRisk(magicAmount);
            var catRisk = magicParams.ComputeCatastrophicRisk(magicAmount);

            // Random modifier selection
            var modifiersAffected = DetermineModifiersAffected(magicParams, magicAmount, random);
            var modifierShare = modifiersAffected > 0 ? magicBenefit / modifiersAffected : 0.0;

            // Apply variance
            var varianceRange = magicParams.VarianceMultiplier * magicAmount;
            var varianceRoll = (random.NextDouble() * 2.0 - 1.0) * varianceRange; // [-variance, +variance]

            // Compute final factors
            var qualityFactor = baseQuality;
            var yieldFactor = baseYield;

            if (modifiersAffected > 0)
            {
                // Apply magic benefit to randomly selected modifiers
                var qualityBoost = modifierShare * (1 + varianceRoll);
                var yieldBoost = modifierShare * (1 + varianceRoll);

                qualityFactor = Math.Clamp(qualityFactor + qualityBoost, 0.0, 1.5); // Can exceed 100%
                yieldFactor = Math.Clamp(yieldFactor + yieldBoost, 0.0, 1.0); // Cap at 100% of input quantity
            }

            var metrics = new ProcessingMetrics(
                QualityFactor: qualityFactor,
                YieldFactor: yieldFactor,
                ActualHeat: heat,
                DestabilisationRisk: destabRisk,
                CatastrophicRisk: catRisk,
                ModifiersAffected: modifiersAffected,
                MagicBenefitApplied: magicBenefit,
                VarianceRoll: varianceRoll);

            return (qualityFactor, yieldFactor, metrics);
        }

        private int DetermineModifiersAffected(MagicAugmentationParams magicParams, double magicAmount, Random random)
        {
            var expectedModifiers = magicParams.ComputeExpectedModifiersAffected(magicAmount);
            
            // Poisson-like distribution
            var baseCount = (int)Math.Floor(expectedModifiers);
            var fractional = expectedModifiers - baseCount;
            
            return random.NextDouble() < fractional ? baseCount + 1 : baseCount;
        }

        private bool CheckDestabilisation(
            MaterialInstance input,
            MagicAugmentationParams magicParams,
            double magicAmount,
            Random random)
        {
            var destabRisk = magicParams.ComputeDestabilisationRisk(magicAmount);
            
            // Stability reduces destabilisation risk
            var stabilityMitigation = input.EffectiveProps.Stability / 200.0; // 0..0.5 reduction
            var effectiveRisk = Math.Max(0, destabRisk - stabilityMitigation);
            
            return random.NextDouble() < effectiveRisk;
        }

        #endregion

        #region Output Creation

        /// <summary>
        /// Rule B: one mass-bearing output receives the full input volume.
        /// </summary>
        private static MaterialInstance DistributeConservedVolumeSingle(MaterialInstance input, MaterialInstance output)
        {
            if (output.MassKg <= 0)
                return output with { Volume = 0.0 };
            return output with { Volume = Math.Max(0.0, input.Volume) };
        }

        /// <summary>
        /// Rule B: split input volume across primary and waste by their mass fractions.
        /// </summary>
        private static (MaterialInstance primary, MaterialInstance? waste) DistributeConservedVolumePair(
            MaterialInstance input,
            MaterialInstance primary,
            MaterialInstance? waste)
        {
            if (waste == null || waste.MassKg <= 0)
                return (DistributeConservedVolumeSingle(input, primary), null);

            var vin = Math.Max(0.0, input.Volume);
            var mTotal = primary.MassKg + waste.MassKg;
            if (mTotal <= 0 || vin <= 0)
                return (primary with { Volume = 0.0 }, waste with { Volume = 0.0 });

            return (
                primary with { Volume = vin * (primary.MassKg / mTotal) },
                waste with { Volume = vin * (waste.MassKg / mTotal) });
        }

        /// <summary>
        /// Rule B: extraction splits input volume between energy primary and drained byproduct by mass.
        /// </summary>
        private static (MaterialInstance energy, MaterialInstance? drained) DistributeConservedVolumeExtraction(
            MaterialInstance input,
            MaterialInstance energy,
            MaterialInstance? drained)
        {
            if (drained == null || drained.MassKg <= 0)
                return (DistributeConservedVolumeSingle(input, energy), null);

            var vin = Math.Max(0.0, input.Volume);
            var mTotal = energy.MassKg + drained.MassKg;
            if (mTotal <= 0 || vin <= 0)
                return (energy with { Volume = 0.0 }, drained with { Volume = 0.0 });

            return (
                energy with { Volume = vin * (energy.MassKg / mTotal) },
                drained with { Volume = vin * (drained.MassKg / mTotal) });
        }

        private MaterialInstance CreateOutput(
            MaterialInstance input,
            ProcessingOutputDef outputDef,
            double qualityFactor,
            double yieldFactor,
            double? overrideQuantityMultiplier = null,
            bool resetYield = false)
        {
            // Apply quality factor to properties (simple scaling for now)
            // Purity scales the output property bonuses — low purity means a weaker product.
            var purityScale = Math.Max(0.1, input.Purity); // Floor at 10% so even zero-purity ore produces *something* useful
            var outputProps = new ProcessedMaterialProps(
                Density: input.EffectiveProps.Density,
                StructuralStrength: input.EffectiveProps.StructuralStrength * (1.0 + qualityFactor * 0.2 * purityScale),
                Durability: input.EffectiveProps.Durability * (1.0 + qualityFactor * 0.2 * purityScale),
                Flexibility: input.EffectiveProps.Flexibility,
                MagicalAffinity: input.EffectiveProps.MagicalAffinity,
                MagicalConductivity: input.EffectiveProps.MagicalConductivity,
                Stability: input.EffectiveProps.Stability,
                InherentEssence: input.EffectiveProps.InherentEssence
            );

            // Use override multiplier when the caller supplies a yield-driven split,
            // otherwise fall back to the recipe's QuantityMultiplier.
            var effectiveMultiplier = overrideQuantityMultiplier ?? outputDef.QuantityMultiplier;

            // Quantity is driven by the effective multiplier × yield (1.0 base, magic can boost/reduce).
            // Purity is NOT a quantity multiplier — it affects property quality above.
            var quantity = input.MassKg * effectiveMultiplier * yieldFactor;
            // Cap quantity at input quantity - never produce more than what went in
            quantity = Math.Min(quantity, input.MassKg);
            var newTier = outputDef.IsWasteOutput ? input.ProcessedTier : input.ProcessedTier + 1;
            var newTags = input.Tags | outputDef.AddTags;

            return new MaterialInstance(
                MaterialId: outputDef.MaterialId,
                State: outputDef.OutputState,
                MassKg: quantity,
                Volume: 0.0,
                Purity: outputDef.IsWasteOutput ? 0.1 : Math.Min(1.0, input.Purity * 1.1), // Slight purity improvement
                ProcessedTier: newTier,
                Tags: newTags,
                EffectiveProps: outputProps,
                WarpedSeverity: input.WarpedSeverity,
                Yield: outputDef.IsWasteOutput ? 1.0 : (resetYield ? 1.0 : input.Yield)  // Waste has no meaningful yield; resetYield consumes ore yield
            );
        }

        /// <summary>
        /// Merges a list of MaterialInstance outputs into a single instance by summing mass and volume
        /// and computing a mass-weighted average purity. Returns null if the list is empty.
        /// </summary>
        private static MaterialInstance MergeOutputGroup(List<MaterialInstance> outputs)
        {
            if (outputs.Count == 0) return null;
            if (outputs.Count == 1) return outputs[0];

            var totalQty = outputs.Sum(o => o.MassKg);
            if (totalQty <= 0) return null;

            var totalVol = outputs.Sum(o => o.Volume);

            // Weighted-average purity: sum(purity_i * mass_i) / totalMass
            var weightedPurity = outputs.Sum(o => o.Purity * o.MassKg) / totalQty;
            weightedPurity = Math.Round(Math.Clamp(weightedPurity, 0.0, 1.0), 2);

            return outputs[0] with
            {
                MassKg = totalQty,
                Purity = weightedPurity,
                Volume = totalVol,
            };
        }

        private Stage1ProcessResult CreateWarpedResult(
            MaterialInstance input,
            MagicAugmentationParams magicParams,
            double magicAmount,
            Random random)
        {
            var severity = Math.Clamp(magicAmount / 10.0, 0.1, 1.0); // Simple severity scaling

            // Randomize properties based on severity
            var warpedProps = new ProcessedMaterialProps(
                Density: RandomizeProperty(input.EffectiveProps.Density, severity, random),
                StructuralStrength: RandomizeProperty(input.EffectiveProps.StructuralStrength, severity, random),
                Durability: RandomizeProperty(input.EffectiveProps.Durability, severity, random),
                Flexibility: RandomizeProperty(input.EffectiveProps.Flexibility, severity, random),
                MagicalAffinity: RandomizeProperty(input.EffectiveProps.MagicalAffinity, severity, random),
                MagicalConductivity: RandomizeProperty(input.EffectiveProps.MagicalConductivity, severity, random),
                Stability: RandomizeProperty(input.EffectiveProps.Stability, severity, random),
                InherentEssence: RandomizeProperty(input.EffectiveProps.InherentEssence, severity, random)
            );

            var quantityDistortion = 1.0 + (random.NextDouble() * 2.0 - 1.0) * severity * 0.5; // ±50% at max severity

            var warpedOutput = new MaterialInstance(
                MaterialId: input.MaterialId,
                State: input.State,
                MassKg: Math.Max(0.1, input.MassKg * quantityDistortion),
                Volume: 0.0,
                Purity: Math.Clamp(input.Purity + (random.NextDouble() * 2.0 - 1.0) * severity * 0.3, 0.1, 1.0),
                ProcessedTier: input.ProcessedTier + 1,
                Tags: input.Tags | ProcessingTag.Warped,
                EffectiveProps: warpedProps,
                WarpedSeverity: severity
            );
            warpedOutput = DistributeConservedVolumeSingle(input, warpedOutput);

            return new Stage1ProcessResult(
                Outcome: ProcessOutcome.Destabilised,
                PrimaryOutput: warpedOutput,
                WarningMessages: new[] { $"Material destabilized! Warped output with severity {severity:P0}" });
        }

        private double RandomizeProperty(double baseValue, double severity, Random random)
        {
            var range = severity * 2.0; // Can go ±200% at max severity
            var multiplier = 1.0 + (random.NextDouble() * 2.0 - 1.0) * range;
            return Math.Max(0, baseValue * multiplier);
        }

        private Stage1ProcessResult CreateCatastrophicResult(MaterialInstance input, double risk)
        {
            return new Stage1ProcessResult(
                Outcome: ProcessOutcome.Catastrophic,
                WarningMessages: new[] { $"CATASTROPHIC FAILURE! Material destroyed. Risk was {risk:P1}" });
        }

        #endregion

        #region Helper Methods

        private ProcessingRecipeDef? GetRecipe(Common.DefinitionId recipeId, IDefinitionStore defs)
        {
            return defs.TryGetProcessingRecipe(recipeId, out var recipe) ? recipe : null;
        }

        private MagicAugmentationParams GetMagicParams(
            Common.EntityId? stationId,
            ProcessingRecipeDef recipe,
            IDefinitionStore defs)
        {
            // Priority: Recipe overrides > Station params > Global defaults
            if (recipe.RecipeMagicOverrides != null)
                return recipe.RecipeMagicOverrides;

            // Get station definition if provided
            if (stationId.HasValue)
            {
                // TODO: Need to convert EntityId to DefinitionId or add station instance lookup
                // For now, return defaults
            }

            return MagicAugmentationParams.Default;
        }

        #endregion
    }
}

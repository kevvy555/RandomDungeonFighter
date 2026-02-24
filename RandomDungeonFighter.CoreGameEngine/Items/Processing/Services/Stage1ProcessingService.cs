using System;
using System.Collections.Generic;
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
            
            // Validate request
            var validation = ValidateRequest(request, defs);
            if (!validation.IsValid)
            {
                return new Stage1ProcessResult(
                    Outcome: ProcessOutcome.FailedInputPreserved,
                    WarningMessages: new[] { validation.ErrorMessage ?? "Unknown error" });
            }

            // Get recipe and station
            var recipe = GetRecipe(request.RecipeId, defs);
            if (recipe == null)
            {
                return new Stage1ProcessResult(
                    Outcome: ProcessOutcome.FailedInputPreserved,
                    WarningMessages: new[] { "Recipe not found" });
            }

            var magicParams = GetMagicParams(request.StationId, recipe, defs);
            var random = request.RandomSeed.HasValue ? new Random(request.RandomSeed.Value) : _defaultRandom;

            // Check for catastrophic failure first (if using magic)
            if (request.MagicAugmentationAmount > 0)
            {
                var catastrophicRisk = magicParams.ComputeCatastrophicRisk(request.MagicAugmentationAmount);
                if (random.NextDouble() < catastrophicRisk)
                {
                    return CreateCatastrophicResult(request.Input, catastrophicRisk);
                }
            }

            // Process based on type
            return recipe.ProcessType switch
            {
                ProcessType.Mechanical => ProcessMechanical(request, recipe, magicParams, random),
                ProcessType.Thermal => ProcessThermal(request, recipe, magicParams, random),
                ProcessType.Purification => ProcessPurification(request, recipe, magicParams, random),
                ProcessType.Stabilisation => ProcessStabilisation(request, recipe, magicParams, random),
                ProcessType.Extraction => ProcessExtraction(request, recipe, defs),
                _ => new Stage1ProcessResult(
                    Outcome: ProcessOutcome.FailedInputPreserved,
                    WarningMessages: new[] { "Unknown process type" })
            };
        }

        public Stage1ValidationResult ValidateRequest(Stage1ProcessRequest request, IDefinitionStore defs)
        {
            if (defs == null)
                return Stage1ValidationResult.Error("DefinitionStore is null");
            
            // Basic input validation
            if (!request.Input.IsValidPurity)
                return Stage1ValidationResult.Error("Invalid input purity (must be 0..1)");

            if (request.Input.IsValidWarpedSeverity == false)
                return Stage1ValidationResult.Error("Invalid warped severity (must be 0..1 if present)");

            if (request.Input.Quantity <= 0)
                return Stage1ValidationResult.Error("Input quantity must be positive");

            // Get recipe
            var recipe = GetRecipe(request.RecipeId, defs);
            if (recipe == null)
                return Stage1ValidationResult.Error($"Recipe {request.RecipeId.Value} not found");

            if (!recipe.IsValid)
                return Stage1ValidationResult.Error("Recipe configuration is invalid");

            // Check material compatibility
            if (recipe.InputMaterialId != request.Input.MaterialId)
                return Stage1ValidationResult.Error($"Recipe requires {recipe.InputMaterialId.Value}, but input is {request.Input.MaterialId.Value}");

            if (recipe.RequiredInputState != request.Input.State)
                return Stage1ValidationResult.Error($"Recipe requires {recipe.RequiredInputState} state, but input is {request.Input.State}");

            // Check processed tier requirement
            if (request.Input.ProcessedTier < recipe.MinProcessedTier)
                return Stage1ValidationResult.Error($"Recipe requires ProcessedTier >= {recipe.MinProcessedTier}, but input is Tier {request.Input.ProcessedTier}");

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

            // Predict deterministic outcome
            return recipe.ProcessType switch
            {
                ProcessType.Mechanical => PredictMechanical(request, recipe),
                ProcessType.Thermal => PredictThermal(request, recipe),
                ProcessType.Purification => PredictPurification(request, recipe),
                ProcessType.Stabilisation => PredictStabilisation(),
                ProcessType.Extraction => PredictExtraction(request, recipe),
                _ => null
            };
        }

        #region Mechanical Processing

        private Stage1ProcessResult ProcessMechanical(
            Stage1ProcessRequest request,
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
            if (request.MagicAugmentationAmount > 0 && CheckDestabilisation(request.Input, magicParams, request.MagicAugmentationAmount, random))
            {
                return CreateWarpedResult(request.Input, magicParams, request.MagicAugmentationAmount, random);
            }

            // Deterministic force check
            if (force < effectiveThreshold)
            {
                return new Stage1ProcessResult(
                    Outcome: ProcessOutcome.FailedInputPreserved,
                    WarningMessages: new[] { $"Insufficient force: {force:F1} < {effectiveThreshold:F1}" });
            }

            // Success: transform material
            var output = CreateOutput(request.Input, recipe.PrimaryOutput, 1.0, 1.0);
            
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
                    ? CreateOutput(request.Input, recipe.WasteOutput, 0.0, 1.0)
                    : null;
                
                return new Stage1ProcessResult(
                    Outcome: ProcessOutcome.FailedInputRuined,
                    WasteOutput: waste,
                    WarningMessages: new[] { $"Overheat: {heat:F1} > {window.H_max:F1} (input ruined)" });
            }

            // In range - apply magic augmentation
            var (qualityFactor, yieldFactor, metrics) = ApplyMagicAugmentation(
                request.Input,
                heat,
                window,
                magicParams,
                request.MagicAugmentationAmount,
                random);

            // Check destabilisation
            if (request.MagicAugmentationAmount > 0 && CheckDestabilisation(request.Input, magicParams, request.MagicAugmentationAmount, random))
            {
                return CreateWarpedResult(request.Input, magicParams, request.MagicAugmentationAmount, random);
            }

            // Create outputs
            var primaryOutput = CreateOutput(request.Input, recipe.PrimaryOutput, qualityFactor, yieldFactor);
            var wasteOutput = recipe.WasteOutput != null
                ? CreateOutput(request.Input, recipe.WasteOutput, 1.0, 1.0 - request.Input.Purity)
                : null;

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

            var qualityFactor = window.ComputeQualityFactor(heat, request.Input.EffectiveProps.Stability / 100.0);
            var yieldFactor = request.Input.Purity;
            
            return ProcessingMetrics.Deterministic(qualityFactor, yieldFactor, heat);
        }

        #endregion

        #region Purification Processing

        private Stage1ProcessResult ProcessPurification(
            Stage1ProcessRequest request,
            ProcessingRecipeDef recipe,
            MagicAugmentationParams magicParams,
            Random random)
        {
            // Purification uses same heat window logic as thermal
            return ProcessThermal(request, recipe, magicParams, random);
        }

        private ProcessingMetrics PredictPurification(Stage1ProcessRequest request, ProcessingRecipeDef recipe)
        {
            return PredictThermal(request, recipe);
        }

        #endregion

        #region Stabilisation Processing

        private Stage1ProcessResult ProcessStabilisation(
            Stage1ProcessRequest request,
            ProcessingRecipeDef recipe,
            MagicAugmentationParams magicParams,
            Random random)
        {
            // Deterministic, safe process
            var stabilityIncrease = recipe.StabilityIncrease!.Value;

            // Create output with increased stability
            var newProps = request.Input.EffectiveProps with
            {
                Stability = Math.Min(100.0, request.Input.EffectiveProps.Stability + stabilityIncrease)
            };

            var output = request.Input with
            {
                ProcessedTier = request.Input.ProcessedTier + 1,
                Tags = request.Input.Tags | ProcessingTag.Stabilized,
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
            ProcessingRecipeDef recipe,
            IDefinitionStore defs)
        {
            // Deterministic, non-augmentable
            var extractionEff = recipe.ExtractionEfficiency!.Value;
            var essenceAmount = request.Input.EffectiveProps.InherentEssence * extractionEff * request.Input.Quantity;

            // Create energy output
            var energyOutput = new MaterialInstance(
                MaterialId: recipe.PrimaryOutput.MaterialId,
                State: MaterialState.Energy,
                Quantity: essenceAmount,
                Purity: 1.0,
                ProcessedTier: 0,
                Tags: ProcessingTag.None,
                EffectiveProps: new ProcessedMaterialProps(0, 0, 0, 0, 0, 0, 0, essenceAmount));

            // Create drained output if specified
            MaterialInstance? drainedOutput = null;
            if (recipe.ByproductOutput != null)
            {
                var drainedProps = request.Input.EffectiveProps with
                {
                    InherentEssence = Math.Max(0, request.Input.EffectiveProps.InherentEssence * (1.0 - extractionEff))
                };

                drainedOutput = request.Input with
                {
                    ProcessedTier = request.Input.ProcessedTier + 1,
                    Tags = request.Input.Tags | ProcessingTag.Drained,
                    EffectiveProps = drainedProps,
                    MaterialId = recipe.ByproductOutput.MaterialId
                };
            }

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
            var baseYield = input.Purity;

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

        private MaterialInstance CreateOutput(
            MaterialInstance input,
            ProcessingOutputDef outputDef,
            double qualityFactor,
            double yieldFactor)
        {
            // Apply quality factor to properties (simple scaling for now)
            var outputProps = new ProcessedMaterialProps(
                Density: input.EffectiveProps.Density,
                StructuralStrength: input.EffectiveProps.StructuralStrength * (1.0 + qualityFactor * 0.2),
                Durability: input.EffectiveProps.Durability * (1.0 + qualityFactor * 0.2),
                Flexibility: input.EffectiveProps.Flexibility,
                MagicalAffinity: input.EffectiveProps.MagicalAffinity,
                MagicalConductivity: input.EffectiveProps.MagicalConductivity,
                Stability: input.EffectiveProps.Stability,
                InherentEssence: input.EffectiveProps.InherentEssence
            );

            var quantity = input.Quantity * outputDef.QuantityMultiplier * yieldFactor;
            // Cap quantity at input quantity - never produce more than what went in
            quantity = Math.Min(quantity, input.Quantity);
            
            var newTier = outputDef.IsWasteOutput ? input.ProcessedTier : input.ProcessedTier + 1;
            var newTags = input.Tags | outputDef.AddTags;

            return new MaterialInstance(
                MaterialId: outputDef.MaterialId,
                State: outputDef.OutputState,
                Quantity: quantity,
                Purity: outputDef.IsWasteOutput ? 0.1 : Math.Min(1.0, input.Purity * 1.1), // Slight purity improvement
                ProcessedTier: newTier,
                Tags: newTags,
                EffectiveProps: outputProps,
                WarpedSeverity: input.WarpedSeverity
            );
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
                Quantity: Math.Max(0.1, input.Quantity * quantityDistortion),
                Purity: Math.Clamp(input.Purity + (random.NextDouble() * 2.0 - 1.0) * severity * 0.3, 0.1, 1.0),
                ProcessedTier: input.ProcessedTier + 1,
                Tags: input.Tags | ProcessingTag.Warped,
                EffectiveProps: warpedProps,
                WarpedSeverity: severity
            );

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

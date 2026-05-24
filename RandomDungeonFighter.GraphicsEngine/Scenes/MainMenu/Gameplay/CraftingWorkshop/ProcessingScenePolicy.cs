using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop;

/// <summary>
/// Pure validation, inventory consolidation, and display helpers for <see cref="ProcessingScene"/>.
/// </summary>
public static class ProcessingScenePolicy
{
    public const double StackKeyTolerance = 0.0001;
    public const double DefaultCreateMaterialPurity = 0.85;

    public enum BeginProcessingBlockReason
    {
        None,
        EmptyQueue,
        NoRecipe,
        MixedMaterialTypes,
        InsufficientEssence,
    }

    public enum MaterialQueueTransferKind
    {
        QueueEntireStack,
        QueuePartialSplit,
    }

    public sealed record MaterialQueueTransferStep(
        MaterialInstance InventoryInstance,
        MaterialQueueTransferKind Kind,
        MaterialInstance QueuedInstance,
        MaterialInstance? UpdatedInventoryInstance);

    public enum ProcessingDebugSection
    {
        MainLayout,
        InventoryTable,
        ProcessingQueue,
        SelectedMaterial,
        CenterPanel,
        OutputPanel,
        ResourceBar,
    }

    public sealed class ProcessingDebugVisualization
    {
        public bool ShowMainLayout { get; set; } = true;
        public bool ShowInventoryTable { get; set; } = true;
        public bool ShowProcessingQueue { get; set; } = true;
        public bool ShowSelectedMaterial { get; set; } = true;
        public bool ShowCenterPanel { get; set; } = true;
        public bool ShowOutputPanel { get; set; } = true;
        public bool ShowResourceBar { get; set; } = true;
    }

    public static ProcessingDebugVisualization ToggleDebugSection(
        ProcessingDebugVisualization flags,
        ProcessingDebugSection section)
    {
        switch (section)
        {
            case ProcessingDebugSection.MainLayout:
                flags.ShowMainLayout = !flags.ShowMainLayout;
                break;
            case ProcessingDebugSection.InventoryTable:
                flags.ShowInventoryTable = !flags.ShowInventoryTable;
                break;
            case ProcessingDebugSection.ProcessingQueue:
                flags.ShowProcessingQueue = !flags.ShowProcessingQueue;
                break;
            case ProcessingDebugSection.SelectedMaterial:
                flags.ShowSelectedMaterial = !flags.ShowSelectedMaterial;
                break;
            case ProcessingDebugSection.CenterPanel:
                flags.ShowCenterPanel = !flags.ShowCenterPanel;
                break;
            case ProcessingDebugSection.OutputPanel:
                flags.ShowOutputPanel = !flags.ShowOutputPanel;
                break;
            case ProcessingDebugSection.ResourceBar:
                flags.ShowResourceBar = !flags.ShowResourceBar;
                break;
        }

        return flags;
    }

    public static BeginProcessingBlockReason ResolveBeginProcessingBlock(
        int queueCount,
        bool hasRecipe,
        bool combineOutputs,
        int distinctMaterialIdsInQueue,
        double magicCost,
        double? characterEssence)
    {
        if (queueCount == 0)
            return BeginProcessingBlockReason.EmptyQueue;
        if (!hasRecipe)
            return BeginProcessingBlockReason.NoRecipe;
        if (combineOutputs && distinctMaterialIdsInQueue > 1)
            return BeginProcessingBlockReason.MixedMaterialTypes;
        if (magicCost > 0 && (characterEssence is null || characterEssence.Value < magicCost))
            return BeginProcessingBlockReason.InsufficientEssence;
        return BeginProcessingBlockReason.None;
    }

    public static string FormatCombineError(BeginProcessingBlockReason reason) =>
        reason switch
        {
            BeginProcessingBlockReason.MixedMaterialTypes => "Error: Can only combine like materials.",
            BeginProcessingBlockReason.InsufficientEssence => "Not Enough Essence",
            _ => string.Empty,
        };

    public static string? FormatBeginProcessingWarn(BeginProcessingBlockReason reason) =>
        reason switch
        {
            BeginProcessingBlockReason.EmptyQueue => "Cannot process: Processing queue is empty",
            BeginProcessingBlockReason.NoRecipe => "Cannot process: No recipe selected",
            _ => null,
        };

    public static int CountDistinctMaterialIds(IEnumerable<MaterialInstance> queue) =>
        queue.Select(m => m.MaterialId).Distinct().Count();

    public static IReadOnlyList<MaterialInstance> SelectProcessInputs(
        bool combineOutputs,
        IReadOnlyList<MaterialInstance> queue)
    {
        if (queue.Count == 0)
            return Array.Empty<MaterialInstance>();
        return combineOutputs
            ? queue.ToList()
            : new List<MaterialInstance> { queue[0] };
    }

    public static Stage1ProcessRequest BuildProcessRequest(
        ProcessingRecipeDef recipe,
        IReadOnlyList<MaterialInstance> inputs,
        bool combineOutputs,
        double heatOrForceSetting,
        double magicAugmentation)
    {
        var processorId = EntityId.New();
        return recipe.ProcessType == ProcessType.Mechanical
            ? new Stage1ProcessRequest(
                ProcessorId: processorId,
                Inputs: inputs,
                RecipeId: recipe.Id,
                CombineOutputs: combineOutputs,
                ForceSetting: heatOrForceSetting,
                MagicAugmentationAmount: magicAugmentation)
            : new Stage1ProcessRequest(
                ProcessorId: processorId,
                Inputs: inputs,
                RecipeId: recipe.Id,
                CombineOutputs: combineOutputs,
                HeatSetting: heatOrForceSetting,
                MagicAugmentationAmount: magicAugmentation);
    }

    public static Stage1ProcessRequest BuildPredictionRequest(
        ProcessingRecipeDef recipe,
        MaterialInstance firstMaterial,
        double heatOrForceSetting,
        double magicAugmentation)
    {
        var inputs = new List<MaterialInstance> { firstMaterial };
        return BuildProcessRequest(recipe, inputs, combineOutputs: false, heatOrForceSetting, magicAugmentation);
    }

    public static string FormatProcessOutcome(ProcessOutcome outcome) =>
        outcome switch
        {
            ProcessOutcome.Success => "SUCCESS",
            ProcessOutcome.Destabilised => "DESTABILISED",
            ProcessOutcome.Catastrophic => "CATASTROPHIC FAILURE",
            ProcessOutcome.FailedInputPreserved => "FAILED (Input Preserved)",
            ProcessOutcome.FailedInputRuined => "FAILED (Input Ruined)",
            _ => "UNKNOWN OUTCOME",
        };

    public static bool ShouldShowEssenceExtractionOverlay(
        ProcessType? processType,
        MaterialState? primaryOutputState) =>
        processType == ProcessType.Extraction && primaryOutputState == MaterialState.Energy;

    public static bool ShouldAddOutputToInventory(ProcessType processType, MaterialState outputState) =>
        !(processType == ProcessType.Extraction && outputState == MaterialState.Energy);

    public static string GetProcessTypeName(ProcessType processType) =>
        processType switch
        {
            ProcessType.Mechanical => "Mechanical",
            ProcessType.Thermal => "Thermal",
            ProcessType.Purification => "Purification",
            ProcessType.Stabilisation => "Stabilisation",
            ProcessType.Extraction => "Extraction",
            _ => processType.ToString(),
        };

    public static string FormatForceRequiredLabel(double thresholdNewtons) =>
        $"Force Required: {thresholdNewtons:F0}N";

    public static string FormatHeatRangeLabel(double minCelsius, double maxCelsius) =>
        $"Heat: {minCelsius:F0}C - {maxCelsius:F0}C";

    public static string FormatOptimalHeatLabel(double optimalCelsius) =>
        $"Optimal Heat: {optimalCelsius:F0}C";

    public static string FormatRequiredStateLabel(MaterialState requiredState) =>
        $"Needed State: {requiredState}";

    public static string FormatMinTierLabel(int minTier) =>
        $"Minimum Tier Required: {minTier}";

    public static string FormatHeatOrForceValueLabel(double value, bool isMechanical) =>
        isMechanical ? $"{value:F0}N" : $"{value:F0}C";

    public static string FormatEssenceHeader(double essenceAmount) =>
        $"Essence: {essenceAmount:F1}";

    public static string FormatEssenceExtractedLabel(double essenceAmount) =>
        $"{essenceAmount:F0} Essence Extracted";

    public static string FormatMagicInfusionRiskTier(double magicAmount) =>
        magicAmount > 50 ? "High" : magicAmount > 20 ? "Moderate" : "Low";

    public static string FormatDestabilisationLabel(double risk) => $"Destabilisation: {risk:P1}";

    public static string FormatCatastrophicLabel(double risk) => $"Catastrophic: {risk:P2}";

    public static string FormatPotentialModifiersLabel(double expectedMods) =>
        $"Potential Modifiers: {expectedMods:F1}";

    public static string FormatScrapYieldPreview(double yieldMassKg, string materialDisplayName) =>
        $"Yields {PhysicalQuantityFormatter.FormatMassKg(yieldMassKg)} of {materialDisplayName}";

    public static string FormatDebugOverlay(ProcessingDebugVisualization flags)
    {
        var modes = new List<string>();
        if (flags.ShowMainLayout) modes.Add("Main");
        if (flags.ShowInventoryTable) modes.Add("Inventory");
        if (flags.ShowProcessingQueue) modes.Add("Queue");
        if (flags.ShowSelectedMaterial) modes.Add("Selected");
        if (flags.ShowCenterPanel) modes.Add("Controls");
        if (flags.ShowOutputPanel) modes.Add("Output");
        if (flags.ShowResourceBar) modes.Add("Resources");
        return $"DEBUG: {string.Join(", ", modes)}";
    }

    public static bool ShouldShowDebugTable(string tableKey, ProcessingDebugVisualization flags) =>
        tableKey switch
        {
            "MainLayout" => flags.ShowMainLayout,
            "InventoryTable" => flags.ShowInventoryTable,
            "ProcessingQueue" => flags.ShowProcessingQueue,
            "SelectedMaterial" => flags.ShowSelectedMaterial,
            "CenterPanel" => flags.ShowCenterPanel,
            "OutputPanel" => flags.ShowOutputPanel,
            "ResourceBar" => flags.ShowResourceBar,
            _ => true,
        };

    public static (byte R, byte G, byte B, byte A) ResolveDebugTableTint(string tableKey, bool shouldShow) =>
        tableKey switch
        {
            "MainLayout" => (255, 0, 0, shouldShow ? (byte)30 : (byte)0),
            "InventoryTable" => (0, 255, 0, shouldShow ? (byte)50 : (byte)0),
            "ProcessingQueue" => (0, 255, 0, shouldShow ? (byte)50 : (byte)0),
            "SelectedMaterial" => (30, 30, 30, shouldShow ? (byte)100 : (byte)0),
            "CenterPanel" => (0, 255, 0, shouldShow ? (byte)30 : (byte)0),
            "OutputPanel" => (148, 0, 211, shouldShow ? (byte)30 : (byte)0),
            "ResourceBar" => (255, 255, 0, shouldShow ? (byte)30 : (byte)0),
            _ => (255, 255, 255, 0),
        };

    public static ProcessingDebugVisualization ToggleAllDebugSections(ProcessingDebugVisualization flags)
    {
        var allOn = flags.ShowMainLayout && flags.ShowInventoryTable &&
                    flags.ShowProcessingQueue && flags.ShowSelectedMaterial &&
                    flags.ShowCenterPanel && flags.ShowOutputPanel &&
                    flags.ShowResourceBar;
        var next = !allOn;
        flags.ShowMainLayout = next;
        flags.ShowInventoryTable = next;
        flags.ShowProcessingQueue = next;
        flags.ShowSelectedMaterial = next;
        flags.ShowCenterPanel = next;
        flags.ShowOutputPanel = next;
        flags.ShowResourceBar = next;
        return flags;
    }

    public static double? ResolveDefaultHeatOrForce(ProcessingRecipeDef? recipe) =>
        recipe?.HeatWindow?.H_opt;

    public static double ClampRequestedQueueAmount(double requestedAmount, double totalAvailableMassKg) =>
        Math.Min(requestedAmount, totalAvailableMassKg);

    public static bool HasPositiveMassToQueue(double amountToAdd) => amountToAdd > 0;

    public static double ComputePartialTakeVolume(double instanceMassKg, double instanceVolume, double takeMassKg) =>
        instanceMassKg > 0
            ? instanceVolume * (takeMassKg / instanceMassKg)
            : 0.0;

    public static MaterialInstance BuildPartialQueuedInstance(MaterialInstance instance, double takeMassKg, double takeVolume) =>
        instance with { MassKg = takeMassKg, Volume = takeVolume };

    public static MaterialInstance BuildPartialInventoryRemainder(
        MaterialInstance instance,
        double takeMassKg,
        double takeVolume) =>
        instance with
        {
            MassKg = instance.MassKg - takeMassKg,
            Volume = Math.Max(0.0, instance.Volume - takeVolume),
        };

    public static IReadOnlyList<MaterialQueueTransferStep> PlanQueueMaterialTransfers(
        double requestedAmount,
        IReadOnlyList<MaterialInstance> availableInstances)
    {
        if (availableInstances.Count == 0)
            return Array.Empty<MaterialQueueTransferStep>();

        var totalAvailable = availableInstances.Sum(m => m.MassKg);
        var amountToAdd = ClampRequestedQueueAmount(requestedAmount, totalAvailable);
        if (!HasPositiveMassToQueue(amountToAdd))
            return Array.Empty<MaterialQueueTransferStep>();

        var steps = new List<MaterialQueueTransferStep>();
        var remainingToRemove = amountToAdd;

        foreach (var instance in availableInstances)
        {
            if (remainingToRemove <= 0)
                break;

            if (instance.MassKg <= remainingToRemove)
            {
                steps.Add(new MaterialQueueTransferStep(
                    instance,
                    MaterialQueueTransferKind.QueueEntireStack,
                    instance,
                    null));
                remainingToRemove -= instance.MassKg;
            }
            else
            {
                var takeMass = remainingToRemove;
                var takeVol = ComputePartialTakeVolume(instance.MassKg, instance.Volume, takeMass);
                var queued = BuildPartialQueuedInstance(instance, takeMass, takeVol);
                var remainder = BuildPartialInventoryRemainder(instance, takeMass, takeVol);
                steps.Add(new MaterialQueueTransferStep(
                    instance,
                    MaterialQueueTransferKind.QueuePartialSplit,
                    queued,
                    remainder));
                remainingToRemove = 0;
            }
        }

        return steps;
    }

    public static bool ShouldPersistResourceChunk(double massKg) => massKg > 0;

    public static double ClampChunkPurity(double purity) =>
        Math.Round(Math.Clamp(purity, 0.0, 1.0), 2);

    public static double ClampChunkYield(double yield) =>
        Math.Clamp(yield, 0.01, 1.0);

    public static bool IsEligibleScrap(PlacedObject obj) =>
        obj.IsScrap && obj.IsActive && obj.MaterialId != default && obj.Mass > 0;

    public static bool MatchesMaterialNameFilter(
        string? filterText,
        string displayName) =>
        string.IsNullOrEmpty(filterText)
        || displayName.Contains(filterText, StringComparison.OrdinalIgnoreCase);

    public static (int R, int G, int B)? ResolveYieldGradeColor(string? estimatedYieldGrade) =>
        estimatedYieldGrade switch
        {
            "High" => (0, 200, 0),
            "Medium" => (220, 180, 0),
            _ => (200, 60, 60),
        };

    public static MaterialInstance? CreateMaterialInstanceFromDefinition(
        MaterialDef materialDef,
        double massKg,
        MaterialState? overrideState = null)
    {
        if (materialDef == null)
            return null;

        var baseProps = materialDef.BaseProps;
        var materialState = overrideState ?? MaterialState.Solid;
        var volume = baseProps.Density > 0 ? massKg / baseProps.Density : 0.0;

        return new MaterialInstance(
            MaterialId: materialDef.Id,
            State: materialState,
            MassKg: massKg,
            Volume: volume,
            Purity: DefaultCreateMaterialPurity,
            ProcessedTier: 0,
            Tags: ProcessingTag.None,
            EffectiveProps: new ProcessedMaterialProps(
                Density: baseProps.Density,
                StructuralStrength: baseProps.StructuralStrength * 100.0,
                Durability: baseProps.Durability * 100.0,
                Flexibility: baseProps.Flexibility * 100.0,
                MagicalAffinity: baseProps.MagicalAffinity * 100.0,
                MagicalConductivity: baseProps.MagicalConductivity * 100.0,
                Stability: baseProps.Stability,
                InherentEssence: baseProps.InherentEssence),
            WarpedSeverity: null);
    }

    public static List<MaterialInstance> ConsolidateMaterialStacks(IEnumerable<MaterialInstance> inventory)
    {
        var comparer = MaterialStackKeyEqualityComparer.Instance;
        var grouped = inventory
            .GroupBy(m => new MaterialStackKey(
                m.MaterialId,
                m.State,
                m.Purity,
                m.ProcessedTier,
                m.Tags,
                m.WarpedSeverity,
                m.Yield),
                comparer)
            .ToList();

        var result = new List<MaterialInstance>(grouped.Count);
        foreach (var group in grouped)
        {
            var totalMassKg = group.Sum(m => m.MassKg);
            var totalVolume = group.Sum(m => m.Volume);
            var firstInstance = group.First();
            result.Add(firstInstance with { MassKg = totalMassKg, Volume = totalVolume });
        }

        return result;
    }

    public readonly record struct MaterialStackKey(
        DefinitionId MaterialId,
        MaterialState State,
        double Purity,
        int ProcessedTier,
        ProcessingTag Tags,
        double? WarpedSeverity,
        double Yield)
    {
        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;
                hash = hash * 31 + MaterialId.GetHashCode();
                hash = hash * 31 + State.GetHashCode();
                hash = hash * 31 + Math.Round(Purity, 4).GetHashCode();
                hash = hash * 31 + ProcessedTier.GetHashCode();
                hash = hash * 31 + Tags.GetHashCode();
                hash = hash * 31 + (WarpedSeverity.HasValue ? Math.Round(WarpedSeverity.Value, 4).GetHashCode() : 0);
                hash = hash * 31 + Math.Round(Yield, 4).GetHashCode();
                return hash;
            }
        }
    }

    public sealed class MaterialStackKeyEqualityComparer : IEqualityComparer<MaterialStackKey>
    {
        public static readonly MaterialStackKeyEqualityComparer Instance = new();

        public bool Equals(MaterialStackKey x, MaterialStackKey y) =>
            x.MaterialId == y.MaterialId &&
            x.State == y.State &&
            Math.Abs(x.Purity - y.Purity) < StackKeyTolerance &&
            x.ProcessedTier == y.ProcessedTier &&
            x.Tags == y.Tags &&
            EqualNullableDouble(x.WarpedSeverity, y.WarpedSeverity) &&
            Math.Abs(x.Yield - y.Yield) < StackKeyTolerance;

        public int GetHashCode(MaterialStackKey obj) => obj.GetHashCode();

        public static bool EqualNullableDouble(double? a, double? b)
        {
            if (a is null && b is null) return true;
            if (a is null || b is null) return false;
            return Math.Abs(a.Value - b.Value) < StackKeyTolerance;
        }
    }
}

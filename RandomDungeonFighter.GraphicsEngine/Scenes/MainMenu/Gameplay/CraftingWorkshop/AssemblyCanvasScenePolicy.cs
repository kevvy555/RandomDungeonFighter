using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop;

/// <summary>
/// Snap, layout, delete, and finalize guards for <see cref="AssemblyCanvasScene"/>.
/// </summary>
public static class AssemblyCanvasScenePolicy
{
    public const int DefaultPanelMargin = 10;
    public const int DefaultPanelGap = 8;
    public const double DefaultSnapDistanceWorld = 50.0;
    public const float DefaultPlacementBaseDistance = 150f;
    public const float DefaultPlacementRingStep = 50f;
    public const int DefaultPlacementAngleStepDegrees = 60;
    public const float DefaultFirstPartOffset = 100f;
    public const float MinimumHitHalfExtent = 6f;

    public enum DeletePartStrategy
    {
        RemoveDirectly,
        DetachViaService,
    }

    public readonly record struct PanelLayout(
        int LeftPanelWidth,
        int CanvasWidth,
        int SummaryPanelWidth,
        int LeftPanelX,
        int CanvasPanelX,
        int SummaryPanelX);

    public readonly record struct Vec2(float X, float Y);

    public readonly record struct PartHitProbe(
        EntityId PartId,
        float CenterX,
        float CenterY,
        float HalfWidth,
        float HalfHeight);

    public static bool IsEmptyEntityId(EntityId id) => id.Value == Guid.Empty;

    public static bool CanAttemptDeletePart(ItemInstance? item, EntityId selectedPartId) =>
        item != null && !IsEmptyEntityId(selectedPartId);

    public static bool IsRootPart(EntityId selectedPartId, EntityId rootPartId) =>
        selectedPartId == rootPartId;

    public static bool PartExists(ItemInstance item, EntityId partId) =>
        item.Parts.ContainsKey(partId);

    public static bool PartHasConnections(IEnumerable<ConnectionInstance> connections, EntityId partId) =>
        connections.Any(c => c.ParentPartId == partId || c.ChildPartId == partId);

    public static DeletePartStrategy ResolveDeleteStrategy(bool partHasConnections) =>
        partHasConnections ? DeletePartStrategy.DetachViaService : DeletePartStrategy.RemoveDirectly;

    public static bool ShouldSkipSnapPreview(bool selectedEmpty, bool partMissing) =>
        selectedEmpty || partMissing;

    public static bool CanApplySnap(SnapCandidate? candidate, EntityId selectedPartId) =>
        candidate != null && !IsEmptyEntityId(selectedPartId);

    public static AnchorKind? ResolveAnchorKindForCategory(PartCategory category) =>
        category switch
        {
            PartCategory.Structural => AnchorKind.Major,
            PartCategory.Finishing => AnchorKind.Major,
            PartCategory.Augment => AnchorKind.Augment,
            _ => AnchorKind.Major,
        };

    public static string FormatCannotDeleteRootMessage() => "Cannot delete root part";

    public static string FormatSnapFailureMessage(IEnumerable<string> violationMessages) =>
        "Cannot snap: " + string.Join(", ", violationMessages);

    public static string FormatSnapStatusMessage(string targetPartName) =>
        "Snap to " + targetPartName;

    public static string FormatDraggingStatusMessage(string partName) =>
        "Dragging: " + partName;

    public static string FormatPlacedStatusMessage(string partName) =>
        "Placed: " + partName;

    public static string FormatInsufficientMaterialMessage(double required, double available) =>
        $"Insufficient material (need {required:F1}, have {available:F1})";

    public static string FormatAddedPartStatusMessage(string partDisplayName) =>
        "Added " + partDisplayName + " - drag to snap";

    public static string? ValidateFinalizeItemName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Name is required.";
        return null;
    }

    public static bool ShouldBlockFinalizeForLifecycle(ItemLifecycleState lifecycleState) =>
        lifecycleState == ItemLifecycleState.Invalid ||
        lifecycleState == ItemLifecycleState.Broken;

    public static string FormatBlockedFinalizeLifecycleMessage(ItemLifecycleState lifecycleState) =>
        $"Cannot finalize: item is {lifecycleState}";

    public static string FormatFinalizeFailureMessage(IEnumerable<string> violationMessages) =>
        "Cannot finalize: " + string.Join(", ", violationMessages);

    public static bool ShouldEnableFinalizeButton(bool validationIsValid) => validationIsValid;

    public static double ComputePartMaterialCost(double defaultWidth, double defaultHeight, double minimumCost = 1.0) =>
        Math.Max(minimumCost, defaultWidth * defaultHeight * 100.0);

    public static bool HasSufficientMaterial(double availableMass, double requiredMass) =>
        availableMass >= requiredMass;

    public static bool MaterialDeductionSucceeded(double consumedMass, double requiredMass) =>
        consumedMass >= requiredMass * 0.99;

    public static PanelLayout ComputeThreeColumnLayout(
        int screenWidth,
        int panelMargin = DefaultPanelMargin,
        int panelGap = DefaultPanelGap,
        double leftRatio = 0.25,
        double canvasRatio = 0.375)
    {
        var totalGap = panelMargin * 2 + panelGap * 2;
        var usable = screenWidth - totalGap;
        var leftPanelWidth = (int)(usable * leftRatio);
        var canvasW = (int)(usable * canvasRatio);
        var summaryPanelWidth = usable - leftPanelWidth - canvasW;
        var leftPanelX = panelMargin;
        var canvasPanelX = leftPanelX + leftPanelWidth + panelGap;
        var summaryPanelX = canvasPanelX + canvasW + panelGap;
        return new PanelLayout(leftPanelWidth, canvasW, summaryPanelWidth, leftPanelX, canvasPanelX, summaryPanelX);
    }

    public static Vec2 ComputeLoosePartPlacementOffset(int existingPartCount)
    {
        if (existingPartCount <= 0)
            return new Vec2(DefaultFirstPartOffset, DefaultFirstPartOffset);

        var angle = (existingPartCount * DefaultPlacementAngleStepDegrees) % 360;
        var distance = DefaultPlacementBaseDistance + (existingPartCount / 6) * DefaultPlacementRingStep;
        var radians = (float)(angle * Math.PI / 180.0);
        return new Vec2(
            (float)Math.Cos(radians) * distance,
            (float)Math.Sin(radians) * distance);
    }

    public static float ComputeHitHalfExtent(double defaultSize, double scale, float minimum = MinimumHitHalfExtent) =>
        Math.Max((float)(defaultSize * scale / 2.0), minimum);

    public static EntityId? TrySelectClosestPart(float canvasX, float canvasY, IEnumerable<PartHitProbe> probes)
    {
        EntityId? closestPart = null;
        var closestDistance = double.MaxValue;

        foreach (var probe in probes)
        {
            var dx = canvasX - probe.CenterX;
            var dy = canvasY - probe.CenterY;
            var distance = Math.Sqrt(dx * dx + dy * dy);

            if (Math.Abs(dx) <= probe.HalfWidth &&
                Math.Abs(dy) <= probe.HalfHeight &&
                distance < closestDistance)
            {
                closestDistance = distance;
                closestPart = probe.PartId;
            }
        }

        return closestPart;
    }

    public static bool ShouldPromoteNewPartToRoot(ItemInstance item, EntityId newPartId) =>
        !item.Parts.ContainsKey(item.RootPartId);

    public static EntityId ResolveSelectionAfterDelete(EntityId rootPartId) => rootPartId;

    public static bool MaterialSummaryStillAvailable(
        IEnumerable<MaterialSummary> summaries,
        MaterialSummary? selected) =>
        selected != null && summaries.Any(s =>
            s.MaterialId == selected.MaterialId && s.TotalMass > 0);
}

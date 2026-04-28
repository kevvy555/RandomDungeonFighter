using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Assembly;

/// <summary>
/// Shared construction path for assembled weapons (structural root + one or two finishing parts).
/// Used by <see cref="DefaultWeaponCatalog"/> and monster weapon generation.
/// </summary>
public static class WeaponItemAssembler
{
    /// <summary>
    /// Builds a single-head weapon: structural root at origin, one finishing part, one major connection.
    /// Uses the first major anchor slot on the structural part (definition order).
    /// </summary>
    public static bool TryBuildSingleHead(
        IDefinitionStore defs,
        EntityId ownerId,
        DefinitionId structId,
        DefinitionId finishId,
        DefinitionId materialId,
        int mq,
        int aq,
        [NotNullWhen(true)] out ItemInstance? item)
    {
        item = null;
        if (!defs.TryGetPart(structId, out var structDef) || !defs.TryGetPart(finishId, out var finishDef))
            return false;

        var majorAnchors = CollectMajorAnchorSlots(structDef);
        if (majorAnchors.Count == 0)
            return false;

        var anchorSlot = majorAnchors[0];
        var rootPartId = EntityId.New();
        var finishPartId = EntityId.New();
        var itemId = EntityId.New();

        var rootPart = CreatePart(rootPartId, structId, materialId, mq, aq, structDef, 0, 0);
        var finishY = -(structDef.DefaultHeight * 0.5 + finishDef.DefaultHeight * 0.3);
        var finishPart = CreatePart(finishPartId, finishId, materialId, mq, aq, finishDef, 0, finishY);

        item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, itemId, rootPartId);
        item.Parts[rootPartId] = rootPart;
        item.Parts[finishPartId] = finishPart;
        item.Connections.Add(new ConnectionInstance(rootPartId, finishPartId, AnchorKind.Major, anchorSlot));
        item.OwnerCharacterId = ownerId;
        item.LifecycleState = ItemLifecycleState.Finalized;
        item.Name = $"{finishDef.DisplayName} on {structDef.DisplayName}";
        return true;
    }

    /// <summary>
    /// Builds a dual-head weapon on the first two major anchor slots of the structural part.
    /// </summary>
    public static bool TryBuildDualHead(
        IDefinitionStore defs,
        EntityId ownerId,
        DefinitionId structId,
        DefinitionId finishId1,
        DefinitionId finishId2,
        DefinitionId materialId,
        int mq,
        int aq,
        [NotNullWhen(true)] out ItemInstance? item)
    {
        item = null;
        if (!defs.TryGetPart(structId, out var structDef) ||
            !defs.TryGetPart(finishId1, out var finishDef1) ||
            !defs.TryGetPart(finishId2, out var finishDef2))
        {
            return false;
        }

        var majorAnchors = CollectMajorAnchorSlots(structDef);
        if (majorAnchors.Count < 2)
            return false;

        var rootPartId = EntityId.New();
        var finishPartId1 = EntityId.New();
        var finishPartId2 = EntityId.New();
        var itemId = EntityId.New();

        var rootPart = CreatePart(rootPartId, structId, materialId, mq, aq, structDef, 0, 0);
        var finishY1 = -(structDef.DefaultHeight * 0.5 + finishDef1.DefaultHeight * 0.3);
        var finishPart1 = CreatePart(finishPartId1, finishId1, materialId, mq, aq, finishDef1, 0, finishY1);
        var finishY2 = structDef.DefaultHeight * 0.5 + finishDef2.DefaultHeight * 0.3;
        var finishPart2 = CreatePart(finishPartId2, finishId2, materialId, mq, aq, finishDef2, 0, finishY2);

        item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, itemId, rootPartId);
        item.Parts[rootPartId] = rootPart;
        item.Parts[finishPartId1] = finishPart1;
        item.Parts[finishPartId2] = finishPart2;
        item.Connections.Add(new ConnectionInstance(rootPartId, finishPartId1, AnchorKind.Major, majorAnchors[0]));
        item.Connections.Add(new ConnectionInstance(rootPartId, finishPartId2, AnchorKind.Major, majorAnchors[1]));
        item.OwnerCharacterId = ownerId;
        item.LifecycleState = ItemLifecycleState.Finalized;
        item.Name = $"{finishDef1.DisplayName} & {finishDef2.DisplayName} on {structDef.DisplayName}";
        return true;
    }

    private static List<string> CollectMajorAnchorSlots(PartDef structDef)
    {
        var slots = new List<string>();
        foreach (var anchor in structDef.Anchors)
        {
            if (anchor.Kind == AnchorKind.Major)
                slots.Add(anchor.AnchorSlotId);
        }
        return slots;
    }

    private static ItemPartComponent CreatePart(
        EntityId partId,
        DefinitionId defId,
        DefinitionId materialId,
        int mq,
        int aq,
        PartDef def,
        double offsetX,
        double offsetY)
    {
        return new ItemPartComponent(
            partId,
            defId,
            materialId,
            mq,
            aq,
            Transform3D.From2D(new Transform2D(offsetX, offsetY, 0, 1, 1)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: def.DefaultWidth,
            height: def.DefaultHeight,
            depth: def.DefaultDepth);
    }
}

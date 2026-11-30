using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Manages equipping and unequipping items on body parts.
/// Validates wear capabilities from the creature's species definition.
/// Enforces wear-layer ordering: innermost-first equip, outermost-first unequip.
/// Supports equip modes (Individual, Separable, Inseparable) and ring logic for fingers.
/// </summary>
public sealed class EquipService
{
    /// <summary>
    /// Resolves the <see cref="WearLayerConfig"/> for a material category string.
    /// Returns <see langword="null"/> if the category is unknown, in which case layer ordering is skipped.
    /// </summary>
    public Func<string, WearLayerConfig?>? LayerConfigResolver { get; set; } = category => category switch
    {
        "Cloth"=>WearLayerConfig.Light,"Leather"=>WearLayerConfig.Medium,"Metal"=>WearLayerConfig.Heavy,_=>null
    };

    /// <summary>
    /// Attempts to equip an item onto a specific body part.
    /// Validates wear capability, slot capacity (using slot costs), and layer ordering.
    /// </summary>
    public EquipResult Equip(
        BodyPartComponent bodyPart,
        EntityId itemId,
        EntityId itemPartId,
        string materialCategory,
        IReadOnlyDictionary<BodyPartType, BodyPartWearCapability>? wearCapabilities)
    {
        ArgumentNullException.ThrowIfNull(bodyPart);

        if (bodyPart.IsSevered)
            return EquipResult.Fail("Cannot equip onto a severed body part.");

        if (bodyPart.ParentBodyPartId != null)
            return EquipResult.Fail("Cannot equip onto an internal organ.");

        // Check species wear capability for this body part type.
        if (wearCapabilities == null ||
            !wearCapabilities.TryGetValue(bodyPart.PartType, out var capability) ||
            !capability.CanWear)
        {
            return EquipResult.Fail($"Body part '{bodyPart.PartType}' cannot wear equipment.");
        }

        // Resolve layer config for the new item.
        var newLayerConfig = LayerConfigResolver?.Invoke(materialCategory);
        int newSlotCost = newLayerConfig?.SlotCost ?? 1;
        int newLayerOrder = newLayerConfig?.LayerOrder ?? 0;

        // Check slot capacity using actual slot costs.
        int usedSlots = CalculateUsedSlots(bodyPart);
        if (usedSlots + newSlotCost > capability.MaxWearSlots)
            return EquipResult.Fail(
                $"Body part '{bodyPart.PartType}' has insufficient wear slots " +
                $"({usedSlots}/{capability.MaxWearSlots} used, need {newSlotCost}).");

        // Enforce innermost-first equip ordering: new item's layer order must be >= max existing.
        if (bodyPart.WornItems.Count > 0)
        {
            int maxExistingLayerOrder = GetMaxLayerOrder(bodyPart);
            if (newLayerOrder < maxExistingLayerOrder)
                return EquipResult.Fail(
                    $"Cannot equip lighter layer (order {newLayerOrder}) on top of heavier layer (order {maxExistingLayerOrder}). " +
                    "Remove outermost layers first.");
        }

        int nextLayerIndex = bodyPart.WornItems.Count > 0
            ? bodyPart.WornItems.Max(w => w.LayerIndex) + 1
            : 0;

        bodyPart.WornItems.Add(new WornItemEntry
        {
            ItemId = itemId,
            ItemPartId = itemPartId,
            LayerIndex = nextLayerIndex,
            MaterialCategory = materialCategory,
        });

        return EquipResult.Ok();
    }

    /// <summary>
    /// Attempts to unequip an item from a specific body part.
    /// Enforces strict reverse-order unequip: only the outermost item can be removed.
    /// Player must manually remove outer layers before inner ones.
    /// </summary>
    public EquipResult Unequip(BodyPartComponent bodyPart, EntityId itemId)
    {
        ArgumentNullException.ThrowIfNull(bodyPart);

        var entry = bodyPart.WornItems.Where(w => w.ItemId == itemId).OrderByDescending(w=>w.LayerIndex).FirstOrDefault();
        if (entry == null)
            return EquipResult.Fail($"Item '{itemId}' is not worn on body part '{bodyPart.PartType}'.");

        // Strict reverse-order: only allow removing the outermost layer.
        int maxLayerIndex = bodyPart.WornItems.Max(w => w.LayerIndex);
        if (entry.LayerIndex < maxLayerIndex)
            return EquipResult.Fail(
                $"Cannot remove inner layer (index {entry.LayerIndex}) while outer layer (index {maxLayerIndex}) is present. " +
                "Remove outermost layers first.");

        bodyPart.WornItems.Remove(entry);
        return EquipResult.Ok();
    }

    /// <summary>
    /// Forces removal of an item from a body part, bypassing layer ordering rules.
    /// Used when a body part is severed — severance rips equipment off regardless of layer order.
    /// </summary>
    public EquipResult ForceUnequip(BodyPartComponent bodyPart, EntityId itemId)
    {
        ArgumentNullException.ThrowIfNull(bodyPart);

        var entry = bodyPart.WornItems.FirstOrDefault(w => w.ItemId == itemId);
        if (entry == null)
            return EquipResult.Fail($"Item '{itemId}' is not worn on body part '{bodyPart.PartType}'.");

        bodyPart.WornItems.Remove(entry);
        return EquipResult.Ok();
    }

    /// <summary>
    /// Equips a ring onto a finger body part. Validates finger-specific ring capacity.
    /// </summary>
    public EquipResult EquipRing(
        BodyPartComponent fingerPart,
        EntityId ringItemId,
        EntityId ringItemPartId,
        IReadOnlyDictionary<BodyPartType, BodyPartWearCapability>? wearCapabilities)
    {
        ArgumentNullException.ThrowIfNull(fingerPart);

        if (fingerPart.PartType != BodyPartType.Finger)
            return EquipResult.Fail($"Body part '{fingerPart.PartType}' is not a finger. Rings can only be equipped on fingers.");

        if (fingerPart.IsSevered)
            return EquipResult.Fail("Cannot equip a ring onto a severed finger.");

        if (fingerPart.ParentBodyPartId != null && fingerPart.OrganType != null)
            return EquipResult.Fail("Cannot equip a ring onto an internal organ.");

        int maxRings = 1;
        if (wearCapabilities != null &&
            wearCapabilities.TryGetValue(BodyPartType.Finger, out var cap))
        {
            maxRings = cap.MaxRings;
        }

        // Count existing rings on this finger (all worn items on a finger are rings).
        int currentRingCount = fingerPart.WornItems.Count;
        if (currentRingCount >= maxRings)
            return EquipResult.Fail(
                $"Finger already has {currentRingCount}/{maxRings} ring(s) equipped.");

        int nextLayerIndex = fingerPart.WornItems.Count > 0
            ? fingerPart.WornItems.Max(w => w.LayerIndex) + 1
            : 0;

        fingerPart.WornItems.Add(new WornItemEntry
        {
            ItemId = ringItemId,
            ItemPartId = ringItemPartId,
            LayerIndex = nextLayerIndex,
            MaterialCategory = "Ring",
        });

        return EquipResult.Ok();
    }

    /// <summary>
    /// Attempts to hold an item in a hand body part.
    /// </summary>
    public EquipResult Hold(
        BodyPartComponent bodyPart,
        EntityId itemId,
        IReadOnlyDictionary<BodyPartType, BodyPartWearCapability>? wearCapabilities)
    {
        ArgumentNullException.ThrowIfNull(bodyPart);

        if (bodyPart.IsSevered)
            return EquipResult.Fail("Cannot hold with a severed body part.");

        if (bodyPart.ParentBodyPartId != null)
            return EquipResult.Fail("Cannot hold with an internal organ.");

        if (wearCapabilities == null ||
            !wearCapabilities.TryGetValue(bodyPart.PartType, out var capability) ||
            !capability.CanHold)
        {
            return EquipResult.Fail($"Body part '{bodyPart.PartType}' cannot hold items.");
        }

        if (bodyPart.HeldItemId != null)
            return EquipResult.Fail($"Body part '{bodyPart.PartType}' is already holding an item.");

        bodyPart.HeldItemId = itemId;
        return EquipResult.Ok();
    }

    /// <summary>
    /// Releases a held item from a hand body part.
    /// </summary>
    public EquipResult Release(BodyPartComponent bodyPart)
    {
        ArgumentNullException.ThrowIfNull(bodyPart);

        if (bodyPart.HeldItemId == null)
            return EquipResult.Fail($"Body part '{bodyPart.PartType}' is not holding any item.");

        bodyPart.HeldItemId = null;
        return EquipResult.Ok();
    }

    // ── Multi-Part Equip (Equip Modes) ──────────────────────────────────

    /// <summary>
    /// Equips a multi-part item across multiple body parts in a single action.
    /// Used for <see cref="EquipMode.Separable"/> and <see cref="EquipMode.Inseparable"/> items.
    /// <para>
    /// For <see cref="EquipMode.Inseparable"/> items, missing/destroyed parts are skipped
    /// (the item can still be equipped with coverage gaps).
    /// </para>
    /// </summary>
    /// <param name="partMappings">Mapping of body parts to the item part that covers them.</param>
    /// <param name="itemId">The entity ID of the parent item.</param>
    /// <param name="materialCategory">Material category string.</param>
    /// <param name="equipMode">The equip mode of the item.</param>
    /// <param name="wearCapabilities">Species-level wear capabilities.</param>
    /// <returns>An <see cref="EquipResult"/> indicating success or failure.</returns>
    public EquipResult EquipMultiPart(
        IReadOnlyList<(BodyPartComponent BodyPart, EntityId ItemPartId)> partMappings,
        EntityId itemId,
        string materialCategory,
        EquipMode equipMode,
        IReadOnlyDictionary<BodyPartType, BodyPartWearCapability>? wearCapabilities)
    {
        if (partMappings == null || partMappings.Count == 0)
            return EquipResult.Fail("No part mappings provided.");

        if (equipMode == EquipMode.Individual)
            return EquipResult.Fail("Use Equip() for Individual equip mode.");

        // Validate all parts can be equipped before making any changes.
        foreach (var (bodyPart, _) in partMappings)
        {
            var check = ValidateEquipPreconditions(bodyPart, materialCategory, wearCapabilities);
            if (!check.Success)
            {
                // Inseparable items with missing parts can still be equipped — skip failures.
                if (equipMode == EquipMode.Inseparable)
                    continue;

                return check;
            }
        }

        // Apply all parts atomically.
        foreach (var (bodyPart, itemPartId) in partMappings)
        {
            var check = ValidateEquipPreconditions(bodyPart, materialCategory, wearCapabilities);
            if (!check.Success)
                continue; // Skip parts that can't be equipped (Inseparable with gaps).

            int nextLayerIndex = bodyPart.WornItems.Count > 0
                ? bodyPart.WornItems.Max(w => w.LayerIndex) + 1
                : 0;

            bodyPart.WornItems.Add(new WornItemEntry
            {
                ItemId = itemId,
                ItemPartId = itemPartId,
                LayerIndex = nextLayerIndex,
                MaterialCategory = materialCategory,
            });
        }

        return EquipResult.Ok();
    }

    /// <summary>
    /// Unequips a multi-part item from all body parts in a single action.
    /// For <see cref="EquipMode.Inseparable"/> items, all parts are removed together.
    /// For <see cref="EquipMode.Separable"/> items, individual parts can also be removed via <see cref="Unequip"/>.
    /// </summary>
    public EquipResult UnequipMultiPart(
        IReadOnlyList<BodyPartComponent> bodyParts,
        EntityId itemId,
        EquipMode equipMode)
    {
        if (bodyParts == null || bodyParts.Count == 0)
            return EquipResult.Fail("No body parts provided.");

        var worn=bodyParts.SelectMany(bp=>bp.WornItems.Where(w=>w.ItemId==itemId).Select(w=>(bp,w))).ToArray();
        if(worn.Length==0)return EquipResult.Fail("Item is not worn.");
        if(worn.Any(x=>x.bp.WornItems.Any(other=>other.ItemId!=itemId&&other.LayerIndex>x.w.LayerIndex)))
            return EquipResult.Fail("Remove outermost layers first.");

        // For Inseparable items, all parts must be removed at once (or by severance).
        // For Separable items, this method removes all remaining parts.
        foreach (var bodyPart in bodyParts)
        {
            var entries = bodyPart.WornItems.Where(w => w.ItemId == itemId).ToList();
            foreach (var entry in entries)
            {
                bodyPart.WornItems.Remove(entry);
            }
        }

        return EquipResult.Ok();
    }

    // ── Private helpers ─────────────────────────────────────────────────

    private EquipResult ValidateEquipPreconditions(
        BodyPartComponent bodyPart,
        string materialCategory,
        IReadOnlyDictionary<BodyPartType, BodyPartWearCapability>? wearCapabilities)
    {
        if (bodyPart.IsSevered)
            return EquipResult.Fail("Cannot equip onto a severed body part.");

        if (bodyPart.ParentBodyPartId != null)
            return EquipResult.Fail("Cannot equip onto an internal organ.");

        if (wearCapabilities == null ||
            !wearCapabilities.TryGetValue(bodyPart.PartType, out var capability) ||
            !capability.CanWear)
        {
            return EquipResult.Fail($"Body part '{bodyPart.PartType}' cannot wear equipment.");
        }

        var newLayerConfig = LayerConfigResolver?.Invoke(materialCategory);
        int newSlotCost = newLayerConfig?.SlotCost ?? 1;
        int newLayerOrder = newLayerConfig?.LayerOrder ?? 0;

        int usedSlots = CalculateUsedSlots(bodyPart);
        if (usedSlots + newSlotCost > capability.MaxWearSlots)
            return EquipResult.Fail(
                $"Body part '{bodyPart.PartType}' has insufficient wear slots.");

        if (bodyPart.WornItems.Count > 0)
        {
            int maxExistingLayerOrder = GetMaxLayerOrder(bodyPart);
            if (newLayerOrder < maxExistingLayerOrder)
                return EquipResult.Fail(
                    "Cannot equip lighter layer on top of heavier layer.");
        }

        return EquipResult.Ok();
    }

    private int CalculateUsedSlots(BodyPartComponent bodyPart)
    {
        int total = 0;
        foreach (var worn in bodyPart.WornItems)
        {
            var config = LayerConfigResolver?.Invoke(worn.MaterialCategory);
            total += config?.SlotCost ?? 1;
        }
        return total;
    }

    private int GetMaxLayerOrder(BodyPartComponent bodyPart)
    {
        int max = 0;
        foreach (var worn in bodyPart.WornItems)
        {
            var config = LayerConfigResolver?.Invoke(worn.MaterialCategory);
            int order = config?.LayerOrder ?? 0;
            if (order > max) max = order;
        }
        return max;
    }
}

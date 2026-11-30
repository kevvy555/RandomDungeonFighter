using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Interfaces;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Services;

/// <summary>
/// Single entry point for picking up <see cref="PlacedObject"/> instances from the world.
/// Validates that the creature has an available hand slot and converts the placed object
/// to the appropriate held type.
/// </summary>
public sealed class PlacedPickupService
{
    private readonly ItemStorageService _itemStorage;

    public PlacedPickupService(ItemStorageService itemStorage)
    {
        _itemStorage = itemStorage ?? throw new ArgumentNullException(nameof(itemStorage));
    }

    /// <summary>
    /// Returns true if the creature can pick up the placed object.
    /// Validates that the creature has at least one empty hand slot.
    /// Creatures with 0 hands cannot pick up anything.
    /// </summary>
    public bool CanPickup(PlacedObject obj, CreatureEntity creature)
    {
        if (obj is null) throw new ArgumentNullException(nameof(obj));
        if (creature is null) throw new ArgumentNullException(nameof(creature));

        return FindEmptySlot(creature) is not null;
    }

    /// <summary>
    /// Attempts to pick up the placed object, placing it into the best available hand slot.
    /// For <see cref="PlacedObjectCategory.Item"/> objects, retrieves the item from storage and
    /// assigns it to the hand. For <see cref="PlacedObjectCategory.BodyPart"/> objects, creates
    /// a <see cref="HeldBodyPart"/> and assigns it.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> if pickup succeeded.
    /// <see langword="false"/> if no hand is available or the object cannot be resolved.
    /// </returns>
    public bool TryPickup(PlacedObject obj, CreatureEntity creature)
    {
        if (obj is null) throw new ArgumentNullException(nameof(obj));
        if (creature is null) throw new ArgumentNullException(nameof(creature));

        var slot = FindEmptySlot(creature);
        if (slot is null)
            return false;

        switch (obj.Category)
        {
            case PlacedObjectCategory.Item:
            case PlacedObjectCategory.Container:
                return TryPickupItem(obj, slot);

            case PlacedObjectCategory.BodyPart:
                return TryPickupBodyPart(obj, slot);

            default:
                return false;
        }
    }

    /// <summary>Physical-session pickup uses the anatomical hand model rather than legacy slots.</summary>
    public bool TryPickupPhysicalBodyPart(PlacedObject obj, CreatureEntity creature)
    {
        ArgumentNullException.ThrowIfNull(obj);
        ArgumentNullException.ThrowIfNull(creature);
        if (!obj.IsActive || obj.PhysicalPosition is not { IsValid: true } ||
            HeldBodyPart.FromPlaced(obj) is not { } held || !creature.TryHoldBodyPart(held))
            return false;
        obj.IsActive = false;
        obj.PhysicalPosition = null;
        return true;
    }

    private bool TryPickupItem(PlacedObject obj, HandSlot slot)
    {
        var item = _itemStorage.GetItem(obj.LinkedItemId);
        if (item is null)
            return false;

        item.WorldPresence = null;
        slot.HeldItemId = item.ItemId;
        obj.IsActive = false;
        return true;
    }

    private static bool TryPickupBodyPart(PlacedObject obj, HandSlot slot)
    {
        var held = new HeldBodyPart
        {
            ObjectId = EntityId.New(),
            DisplayName = obj.DisplayName,
            SpeciesId = obj.SpeciesId.Value,
            PrimaryMaterialId = obj.MaterialId,
            PartType = Enum.TryParse<BodyPartType>(obj.PartType, out var pt) ? pt : BodyPartType.Hand,
            Width = 0.1,
            Height = 0.15,
            Depth = 0.05
        };

        slot.HeldItemId = held.ObjectId;
        obj.IsActive = false;
        return true;
    }

    private static HandSlot? FindEmptySlot(CreatureEntity creature)
    {
        foreach (var slot in creature.HandSlots)
        {
            if (slot.IsEmpty)
                return slot;
        }
        return null;
    }
}

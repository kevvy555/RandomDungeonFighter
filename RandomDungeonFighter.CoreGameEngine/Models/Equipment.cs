using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Models;

public enum EquipmentSlot
{
    MainHand,
    OffHand,
    Head,
    Chest,
    Legs,
    Feet
}

public enum EquipmentResultStatus
{
    Success,
    SlotOccupied,
    SlotEmpty,
    ItemNotFound
}

public sealed record EquipmentResult(EquipmentResultStatus Status, EntityId? PreviousItemId = null)
{
    public bool Success => Status == EquipmentResultStatus.Success;
}

/// <summary>
/// Aggregate that owns a character's equipped item slots and enforces slot rules.
/// </summary>
public sealed class Equipment
{
    private readonly Dictionary<EquipmentSlot, EntityId> _slots = new();

    public IReadOnlyDictionary<EquipmentSlot, EntityId> Slots => _slots;

    public EntityId? GetSlot(EquipmentSlot slot)
        => _slots.TryGetValue(slot, out var id) ? id : null;

    public bool IsSlotOccupied(EquipmentSlot slot) => _slots.ContainsKey(slot);

    public EquipmentResult Equip(EquipmentSlot slot, EntityId itemId)
    {
        if (_slots.ContainsKey(slot))
            return new EquipmentResult(EquipmentResultStatus.SlotOccupied, _slots[slot]);

        _slots[slot] = itemId;
        return new EquipmentResult(EquipmentResultStatus.Success);
    }

    public EquipmentResult Unequip(EquipmentSlot slot)
    {
        if (!_slots.Remove(slot, out var previousId))
            return new EquipmentResult(EquipmentResultStatus.SlotEmpty);

        return new EquipmentResult(EquipmentResultStatus.Success, previousId);
    }

    /// <summary>
    /// Returns all currently equipped item IDs.
    /// </summary>
    public IReadOnlyList<EntityId> GetAllEquippedIds() => _slots.Values.ToList();
}

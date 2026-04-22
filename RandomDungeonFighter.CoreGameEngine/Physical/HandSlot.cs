using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Represents a single hand slot on a creature.
/// A hand can hold either an equipped item (weapon/tool) or a loose held item — never both.
/// Species with 0 hands cannot hold or equip anything.
/// </summary>
public sealed class HandSlot
{
    /// <summary>Zero-based index of this hand (0 = primary, 1 = off-hand, etc.).</summary>
    public int SlotIndex { get; init; }

    private EntityId? _equippedItemId;
    private EntityId? _heldItemId;

    /// <summary>
    /// The equipped item in this hand (weapon or tool).
    /// Setting this clears <see cref="HeldItemId"/>.
    /// </summary>
    public EntityId? EquippedItemId
    {
        get => _equippedItemId;
        set
        {
            if (value.HasValue && _heldItemId.HasValue)
                throw new InvalidOperationException(
                    $"Hand slot {SlotIndex} already holds an item. Clear HeldItemId before equipping.");
            _equippedItemId = value;
        }
    }

    /// <summary>
    /// A loose item being held (not equipped) in this hand.
    /// Setting this clears <see cref="EquippedItemId"/>.
    /// </summary>
    public EntityId? HeldItemId
    {
        get => _heldItemId;
        set
        {
            if (value.HasValue && _equippedItemId.HasValue)
                throw new InvalidOperationException(
                    $"Hand slot {SlotIndex} already has an equipped item. Clear EquippedItemId before holding.");
            _heldItemId = value;
        }
    }

    /// <summary>True when this hand is completely empty.</summary>
    public bool IsEmpty => !_equippedItemId.HasValue && !_heldItemId.HasValue;

    /// <summary>Clears both equipped and held item IDs.</summary>
    public void Clear()
    {
        _equippedItemId = null;
        _heldItemId = null;
    }
}

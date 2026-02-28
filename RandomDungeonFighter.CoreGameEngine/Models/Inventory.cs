using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Models;

public enum InventoryResultStatus
{
    Success,
    AlreadyExists,
    NotFound,
    CapacityExceeded
}

public sealed record InventoryResult(InventoryResultStatus Status)
{
    public bool Success => Status == InventoryResultStatus.Success;
}

/// <summary>
/// Aggregate that owns a character's inventory item IDs and enforces business rules
/// (duplicate prevention, capacity limits). Mass/encumbrance is resolved externally
/// by the caller (service or resolver) — this aggregate does not look up item definitions.
/// </summary>
public sealed class Inventory
{
    private readonly List<EntityId> _itemIds = new();

    public int Capacity { get; set; } = int.MaxValue;

    public IReadOnlyList<EntityId> ItemIds => _itemIds;
    public int Count => _itemIds.Count;

    public bool Contains(EntityId itemId) => _itemIds.Contains(itemId);

    public InventoryResult Add(EntityId itemId)
    {
        if (_itemIds.Contains(itemId))
            return new InventoryResult(InventoryResultStatus.AlreadyExists);

        if (_itemIds.Count >= Capacity)
            return new InventoryResult(InventoryResultStatus.CapacityExceeded);

        _itemIds.Add(itemId);
        return new InventoryResult(InventoryResultStatus.Success);
    }

    public InventoryResult Remove(EntityId itemId)
    {
        if (!_itemIds.Remove(itemId))
            return new InventoryResult(InventoryResultStatus.NotFound);

        return new InventoryResult(InventoryResultStatus.Success);
    }
}

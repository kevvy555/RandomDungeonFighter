using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Services;

/// <summary>
/// Simple in-memory storage for crafted item instances.
/// In a real implementation, this would persist to disk.
/// </summary>
public sealed class ItemStorageService
{
    private readonly Dictionary<EntityId, ItemInstance> _items = new();

    public void StoreItem(ItemInstance item)
    {
        _items[item.ItemId] = item;
    }

    public ItemInstance? GetItem(EntityId itemId)
    {
        return _items.TryGetValue(itemId, out var item) ? item : null;
    }

    public IReadOnlyList<ItemInstance> GetItemsForCharacter(EntityId characterId)
    {
        return _items.Values
            .Where(i => i.OwnerCharacterId.HasValue && i.OwnerCharacterId.Value == characterId)
            .ToList();
    }

    public IReadOnlyList<ItemInstance> GetAll() => _items.Values.ToList();

    public void RemoveItem(EntityId itemId)
    {
        _items.Remove(itemId);
    }
}

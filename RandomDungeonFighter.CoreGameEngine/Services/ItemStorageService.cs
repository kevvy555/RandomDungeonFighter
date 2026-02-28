using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.Services;

/// <summary>
/// In-memory storage for crafted item instances, optionally backed by an <see cref="IItemStore"/>
/// for persistence across sessions. When an <see cref="IItemStore"/> is provided, items are
/// loaded on first access and saved automatically on store/remove operations.
/// </summary>
public sealed class ItemStorageService
{
    private readonly Dictionary<EntityId, ItemInstance> _items = new();
    private readonly IItemStore? _store;
    private bool _loaded;

    public ItemStorageService() : this(null) { }

    public ItemStorageService(IItemStore? store)
    {
        _store = store;
    }

    /// <summary>
    /// Loads persisted items from the backing store. Call once at startup.
    /// No-op if no backing store is configured or items are already loaded.
    /// </summary>
    public async System.Threading.Tasks.Task LoadAsync(System.Threading.CancellationToken cancellationToken = default)
    {
        if (_store == null || _loaded)
            return;

        var doc = await _store.GetAsync(cancellationToken);
        foreach (var dto in doc.Items)
        {
            var item = dto.ToDomain();
            _items[item.ItemId] = item;
        }

        _loaded = true;
        System.Diagnostics.Debug.WriteLine($"ItemStorageService: Loaded {_items.Count} items from store.");
    }

    public void StoreItem(ItemInstance item)
    {
        _items[item.ItemId] = item;
        PersistAsync();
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
        PersistAsync();
    }

    /// <summary>
    /// Explicitly flush all in-memory items to the backing store.
    /// No-op if no backing store is configured.
    /// </summary>
    public void FlushToDisk()
    {
        PersistAsync();
    }

    private void PersistAsync()
    {
        if (_store == null)
            return;

        var doc = new ItemsDocument
        {
            Items = _items.Values.Select(i => i.ToDto()).ToList()
        };

        _ = _store.SaveAsync(doc);
    }
}

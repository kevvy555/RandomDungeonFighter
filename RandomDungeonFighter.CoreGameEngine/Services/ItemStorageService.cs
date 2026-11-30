using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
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
    private readonly object _writeGate = new();
    private Task _pendingWrite = Task.CompletedTask;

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

    /// <summary>Replace live workspace only after a full save generation was validated.
    /// Retain current items owned by unrelated character profiles.</summary>
    public void RestorePhysicalItems(IEnumerable<ItemInstance> snapshot,IReadOnlySet<EntityId> unrelatedProfiles)
    {
        var restored=snapshot.Where(i=>i.OwnerCharacterId is not { } owner||!unrelatedProfiles.Contains(owner)).ToDictionary(i=>i.ItemId);
        foreach(var existing in _items.Values)
            if(existing.OwnerCharacterId is { } owner&&unrelatedProfiles.Contains(owner)&&!restored.TryAdd(existing.ItemId,existing))
                throw new InvalidDataException("Saved item conflicts with another character profile.");
        _items.Clear();
        foreach(var entry in restored)_items.Add(entry.Key,entry.Value);
        _loaded=true;
    }

    public void StoreItem(ItemInstance item)
    {
        _items[item.ItemId] = item;
        PersistAsync();
    }

    /// <summary>Persist related item mutations in one complete item-store snapshot.</summary>
    public void StoreItems(IEnumerable<ItemInstance> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var snapshot=items.ToArray();
        foreach(var item in snapshot)ArgumentNullException.ThrowIfNull(item);
        foreach(var item in snapshot)_items[item.ItemId]=item;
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

    // ── Container-based operations ──────────────────────────────────────

    /// <summary>
    /// Stores an item in both in-memory storage and a container.
    /// The item is added to the container's contents list (volume/weight tracked by the container).
    /// Returns <see langword="false"/> if the container rejects the item (capacity exceeded).
    /// </summary>
    public bool Store(IContainer container, ItemInstance item)
    {
        if (container is null) throw new ArgumentNullException(nameof(container));
        if (item is null) throw new ArgumentNullException(nameof(item));

        double volume = ComputeVolumeLitres(item);
        double weight = ComputeWeightKg(item);

        if (!container.TryAdd(item.ItemId, volume, weight))
            return false;

        _items[item.ItemId] = item;
        PersistAsync();
        return true;
    }

    /// <summary>
    /// Retrieves an item that is stored in the given container.
    /// Returns <see langword="null"/> if the item is not present in both the container
    /// and in-memory storage.
    /// </summary>
    public ItemInstance? TryGet(IContainer container, Guid itemId)
    {
        if (container is null) throw new ArgumentNullException(nameof(container));

        var entityId = new EntityId(itemId);
        bool inContainer = false;
        foreach (var id in container.Contents)
        {
            if (id == entityId)
            {
                inContainer = true;
                break;
            }
        }

        if (!inContainer)
            return null;

        return _items.TryGetValue(entityId, out var item) ? item : null;
    }

    /// <summary>
    /// Removes an item from a container and from in-memory storage.
    /// Returns <see langword="false"/> if the item was not found in the container.
    /// </summary>
    public bool Remove(IContainer container, Guid itemId)
    {
        if (container is null) throw new ArgumentNullException(nameof(container));

        var entityId = new EntityId(itemId);
        if (!container.Remove(entityId))
            return false;

        _items.Remove(entityId);
        PersistAsync();
        return true;
    }

    private static double ComputeVolumeLitres(ItemInstance item)
    {
        double total = 0.0;
        foreach (var (_, part) in item.Parts)
            total += part.Volume * 1000.0; // m³ → litres
        return total;
    }

    private static double ComputeWeightKg(ItemInstance item)
    {
        double total = 0.0;
        foreach (var (_, part) in item.Parts)
            total += part.Mass;
        return total;
    }

    /// <summary>
    /// Explicitly flush all in-memory items to the backing store.
    /// No-op if no backing store is configured.
    /// </summary>
    public void FlushToDisk()
    {
        PersistAsync();
    }

    /// <summary>Wait for the latest complete item snapshot, reporting persistence errors to the caller.</summary>
    public Task FlushToDiskAsync() => QueuePersist();

    private void PersistAsync() => _ = QueuePersist();

    private Task QueuePersist()
    {
        if (_store == null)
            return Task.CompletedTask;
        var doc = new ItemsDocument { Items = _items.Values.Select(i => i.ToDto()).ToList() };
        lock(_writeGate)
        {
            _pendingWrite=WriteAfterAsync(_pendingWrite,doc);
            return _pendingWrite;
        }
    }

    private async Task WriteAfterAsync(Task previous,ItemsDocument document)
    {
        // A later full snapshot can recover a failed earlier write. Serialize
        // writes so an older snapshot can never overwrite the latest one.
        try { await previous.ConfigureAwait(false); }
        catch(Exception error) { System.Diagnostics.Debug.WriteLine($"Previous item save failed: {error}"); }
        await _store!.SaveAsync(document).ConfigureAwait(false);
    }
}

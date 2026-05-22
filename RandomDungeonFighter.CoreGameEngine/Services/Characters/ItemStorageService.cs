using System;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.Services.Characters;

/// <summary>
/// In-memory storage for crafted item instances, optionally backed by an <see cref="IItemStore"/>.
/// </summary>
public sealed class ItemStorageService
{
    private readonly Dictionary<EntityId, ItemInstance> _items = new();
    private readonly IItemStore? _store;
    private readonly IDefinitionStore? _definitions;
    private readonly PersistenceWriteGate _writeGate;
    private bool _loaded;

    public ItemStorageService() : this(null, null, null) { }

    public ItemStorageService(IItemStore? store, IDefinitionStore? definitions = null, PersistenceWriteGate? writeGate = null)
    {
        _store = store;
        _definitions = definitions;
        _writeGate = writeGate ?? new PersistenceWriteGate();
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (_store == null || _loaded)
            return;

        var doc = await _store.GetAsync(cancellationToken);
        foreach (var dto in doc.Items)
        {
            var item = dto.ToDomain(_definitions);
            _items[item.ItemId] = item;
        }

        _loaded = true;
        System.Diagnostics.Debug.WriteLine($"ItemStorageService: Loaded {_items.Count} items from store.");
    }

    public void StoreItem(ItemInstance item) => _items[item.ItemId] = item;

    public ItemInstance? GetItem(EntityId itemId)
        => _items.TryGetValue(itemId, out var item) ? item : null;

    public IReadOnlyList<ItemInstance> GetItemsForCharacter(EntityId characterId)
        => _items.Values
            .Where(i => i.OwnerCharacterId.HasValue && i.OwnerCharacterId.Value == characterId)
            .ToList();

    public IReadOnlyList<ItemInstance> GetAll() => _items.Values.ToList();

    public void RemoveItem(EntityId itemId) => _items.Remove(itemId);

    public bool Store(IContainer container, ItemInstance item)
    {
        if (container is null) throw new ArgumentNullException(nameof(container));
        if (item is null) throw new ArgumentNullException(nameof(item));

        double volume = ComputeVolumeLitres(item);
        double weight = ComputeWeightKg(item);

        if (!container.TryAdd(item.ItemId, volume, weight))
            return false;

        _items[item.ItemId] = item;
        return true;
    }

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

    public bool Remove(IContainer container, Guid itemId)
    {
        if (container is null) throw new ArgumentNullException(nameof(container));

        var entityId = new EntityId(itemId);
        if (!container.Remove(entityId))
            return false;

        _items.Remove(entityId);
        return true;
    }

    public async Task FlushToDiskAsync(CancellationToken cancellationToken = default)
    {
        if (_store == null)
            return;

        await _writeGate.RunAsync(async () =>
        {
            var doc = new ItemsDocument
            {
                Items = _items.Values.Select(i => i.ToDto()).ToList()
            };

            await _store.SaveAsync(doc, cancellationToken);
        }, cancellationToken);
    }

    private static double ComputeVolumeLitres(ItemInstance item)
    {
        double total = 0.0;
        foreach (var (_, part) in item.Parts)
            total += part.Volume * 1000.0;
        return total;
    }

    private static double ComputeWeightKg(ItemInstance item)
    {
        double total = 0.0;
        foreach (var (_, part) in item.Parts)
            total += part.Mass;
        return total;
    }
}

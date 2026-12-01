using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Commands;
using RandomDungeonFighter.CoreGameEngine.Commands.Handlers;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Services;

public sealed class CharacterService
{
    private readonly ICharacterStore _store;
    private readonly ItemStorageService _itemStorage;
    private readonly CommandDispatcher _dispatcher;
    private readonly ContainerService _containers;
    private Character? _currentCharacter;
    private readonly Func<DefinitionId,double>? _density;

    public Character? CurrentCharacter => _currentCharacter;
    public ItemStorageService ItemStorage => _itemStorage;
    public CommandDispatcher Dispatcher => _dispatcher;

    public CharacterService(ICharacterStore store, ItemStorageService itemStorage, Func<DefinitionId,double>? density = null,
        IDefinitionStore? definitions = null, ISpeciesDefinitionService? species = null)
    {
        _store = store;
        _itemStorage = itemStorage;
        _density = density;

        _containers = new ContainerService(itemStorage, density, definitions);
        var inventoryHandler = new InventoryCommandHandler(ResolveCharacter, _itemStorage, _containers);
        var equipmentHandler = new EquipmentCommandHandler(ResolveCharacter,
            species is null?null:species.GetDefinition,definitions is null?null:new ArmourCoverageBuilder(definitions),
            _itemStorage.GetItem,_containers,_itemStorage.StoreItem,definitions);

        _dispatcher = new CommandDispatcher();
        _dispatcher.Register<AddItemToContainerCommand>(inventoryHandler.HandleAdd);
        _dispatcher.Register<RemoveItemFromContainerCommand>(inventoryHandler.HandleRemove);
        _dispatcher.Register<StoreItemCommand>(inventoryHandler.HandleStore);
        _dispatcher.Register<EquipItemCommand>(equipmentHandler.HandleEquip);
        _dispatcher.Register<UnequipItemCommand>(equipmentHandler.HandleUnequip);
    }

    private Character? ResolveCharacter(EntityId id)
        => _currentCharacter?.Id == id ? _currentCharacter : null;

    public async Task<bool> AnyCharactersAsync(CancellationToken cancellationToken = default)
    {
        var doc = await _store.GetAsync(cancellationToken);
        return doc.Characters.Count > 0;
    }

    public async Task<List<Character>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var doc = await _store.GetAsync(cancellationToken);
        return doc.Characters.Select(dto => BindResources(dto.ToDomain())!).ToList();
    }

    public async Task<Character> CreateAsync(string name, CancellationToken cancellationToken = default)
    {
        var doc = await _store.GetAsync(cancellationToken);

        var rng = new Random();
        var maxHealth = rng.Next(50, 151); // 50–150 inclusive

        var created = new Character
        {
            Id = EntityId.New(),
            Name = name,
            Kind = CharacterKind.Player,
            Health = maxHealth,
            MaxHealth = maxHealth,
            HealthRegenPerSecond = 1f
        };

        doc.Characters.Add(created.ToDto());
        await _store.SaveAsync(doc, cancellationToken);
        return created;
    }

    public void SetCurrentCharacter(Character? character)
    {
        _currentCharacter = BindResources(character);
        PersistCurrentCharacterIdAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Sets the in-memory current character without triggering a fire-and-forget persist.
    /// Use this when the caller will explicitly save the document afterwards to avoid
    /// a race condition where the fire-and-forget save overwrites a later save.
    /// </summary>
    public void SetCurrentCharacterLocal(Character? character)
    {
        _currentCharacter = BindResources(character);
    }

    /// <summary>Persist a selection before publishing it in memory; callers can observe failure.</summary>
    public async Task SetCurrentCharacterAsync(Character character, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(character);
        var doc = await _store.GetAsync(cancellationToken);
        doc.CurrentCharacterId = character.Id.Value;
        await _store.SaveAsync(doc, cancellationToken);
        _currentCharacter = BindResources(character);
    }

    private Character? BindResources(Character? character)
    {
        if(character is not null&&_density is not null)
            foreach(var chunk in character.ResourceChunks.Values)
                if(!chunk.HasDensityResolver)chunk.BindDensityResolver(_density);
        return character;
    }

    public Character? GetCurrentCharacter()
    {
        return _currentCharacter;
    }

    /// <summary>
    /// Restores the persisted current-character selection from the store.
    /// If the saved ID no longer exists, defaults to the first character.
    /// </summary>
    public async Task RestoreCurrentCharacterAsync(CancellationToken cancellationToken = default)
    {
        var doc = await _store.GetAsync(cancellationToken);
        if (doc.CurrentCharacterId is null || doc.Characters.Count == 0)
        {
            if (doc.Characters.Count > 0)
            {
                var first = doc.Characters[0].ToDomain();
                _currentCharacter = BindResources(first);
                doc.CurrentCharacterId = first.Id.Value;
                await _store.SaveAsync(doc, cancellationToken);
                System.Diagnostics.Debug.WriteLine($"CharacterService: No persisted selection — defaulted to '{first.Name}'");
            }
            return;
        }

        var idStr = doc.CurrentCharacterId.Value.ToString("D");
        var dto = doc.Characters.FirstOrDefault(c => c.CharacterId == idStr);
        if (dto is not null)
        {
            _currentCharacter = BindResources(dto.ToDomain());
            System.Diagnostics.Debug.WriteLine($"CharacterService: Restored current character '{_currentCharacter.Name}'");
        }
        else if (doc.Characters.Count > 0)
        {
            var first = doc.Characters[0].ToDomain();
            _currentCharacter = BindResources(first);
            doc.CurrentCharacterId = first.Id.Value;
            await _store.SaveAsync(doc, cancellationToken);
            System.Diagnostics.Debug.WriteLine($"CharacterService: Persisted ID not found — defaulted to '{first.Name}'");
        }
    }

    /// <summary>
    /// Saves the CurrentCharacterId to the document without touching character data.
    /// Fire-and-forget safe — errors are logged.
    /// </summary>
    private async Task PersistCurrentCharacterIdAsync()
    {
        try
        {
            var doc = await _store.GetAsync();
            doc.CurrentCharacterId = _currentCharacter?.Id.Value;
            await _store.SaveAsync(doc);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"CharacterService: Failed to persist current character ID: {ex.Message}");
        }
    }

    public bool AddItemToInventory(EntityId itemId)
    {
        if (_currentCharacter == null)
            return false;

        var result = _dispatcher.Dispatch<InventoryCommandResult>(
            new AddItemToContainerCommand(_currentCharacter.Id, itemId));
        return result.Success;
    }

    public bool RemoveItemFromInventory(EntityId itemId)
    {
        if (_currentCharacter == null)
            return false;

        var result = _dispatcher.Dispatch<InventoryCommandResult>(
            new RemoveItemFromContainerCommand(_currentCharacter.Id, itemId));
        return result.Success;
    }

    /// <summary>
    /// Stores a finalized item and assigns it to the current character's inventory.
    /// Returns false if no current character is set.
    /// </summary>
    public bool StoreItemForCurrentCharacter(ItemInstance item)
    {
        if (_currentCharacter == null)
        {
            _itemStorage.StoreItem(item);
            return false;
        }

        var result = _dispatcher.Dispatch<StoreItemCommandResult>(
            new StoreItemCommand(_currentCharacter.Id, item));
        return result.Success;
    }

    /// <summary>Legacy DD-12 pickup order: container first, then an empty hand.</summary>
    public bool TryStoreWorldItem(ItemInstance item,EntityId? sourceOwner=null)
    {
        ArgumentNullException.ThrowIfNull(item);
        var character=_currentCharacter;
        if(character is null||character.IsDead||!ReferenceEquals(_itemStorage.GetItem(item.ItemId),item)||
            !_containers.TryGetIndependentTree(item,out var tree)||!_containers.TryGetItemLoad(item,out _,out _)||
            tree.Any(entry=>character.OwnsItem(entry.ItemId)||entry.OwnerCharacterId.HasValue&&entry.OwnerCharacterId!=sourceOwner))
            return false;

        // Plan the physical transfer without publishing a temporary owner or a
        // partial container snapshot. AdoptPickedUpTree writes the entire store
        // including the modified destination compartment in one snapshot.
        if(!_containers.TryStoreInCarriedCompartment(character,item,persist:false)&&!character.TryHoldItem(item.ItemId))
            return false;
        AdoptPickedUpTree(character,tree);
        return true;
    }

    public bool TryStorePickedUpItem(ItemInstance item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var character = _currentCharacter;
        if (character is null || character.IsDead)
            return false;

        if(!_containers.TryGetItemTree(item,out var tree))return false;
        var priorOwner=item.OwnerCharacterId;
        var wasOwned=character.OwnsItem(item.ItemId);
        if(tree.Skip(1).Any(child=>character.OwnsItem(child.ItemId)||child.OwnerCharacterId.HasValue&&child.OwnerCharacterId!=priorOwner))return false;
        item.OwnerCharacterId = character.Id;
        if (StoreItemForCurrentCharacter(item))
        {
            AdoptPickedUpTree(character,tree);
            return true;
        }

        if (!character.TryHoldItem(item.ItemId))
        {
            // Store command may register ownership before reporting a missing container.
            // Failed world pickup must leave the original owner and drop intact.
            if(!wasOwned)character.RemoveOwnedItem(item.ItemId);
            item.OwnerCharacterId=priorOwner;
            _itemStorage.StoreItem(item);
            return false;
        }

        AdoptPickedUpTree(character,tree);
        return true;
    }

    private void AdoptPickedUpTree(Character character,IReadOnlyList<ItemInstance> tree)
    {
        foreach(var entry in tree)
        {
            character.AddOwnedItem(entry.ItemId);
            entry.OwnerCharacterId=character.Id;
            entry.WorldPresence=null;
        }
        _itemStorage.StoreItems(tree);
    }

    /// <summary>Delete one inventory entry without leaving an anatomical or container reference.</summary>
    public bool TryDeleteInventoryObject(EntityId id)
    {
        var character=_currentCharacter;
        if(character is null||character.IsDead||!character.OwnsItem(id))return false;
        if(character.GetResourceChunk(id) is not null)return character.RemoveResourceChunk(id);
        if(character.HeldBodyParts.ContainsKey(id))return false; // Legacy body-part filter is inspect-only for deletion.
        if(_itemStorage.GetItem(id) is not { } item||item.OwnerCharacterId!=character.Id||
            item.Parts.Values.Any(p=>p.Compartment is { Contents.Count:>0 })||
            character.BodyParts.Any(p=>p.WornItems.Any(w=>w.ItemId==id)))return false;
        if(!_containers.TryExtractForEquipment(character,item))return false;
        while(character.TryReleaseItem(id)) { }
        character.RemoveOwnedItem(id);
        _itemStorage.RemoveItem(id);
        return true;
    }

    public bool TryDeleteMaterial(DefinitionId materialId)
    {
        if(_currentCharacter is not { IsDead:false } character)return false;
        var ids=character.GetChunksByMaterial(materialId).Select(c=>c.Id).ToArray();
        foreach(var id in ids)character.RemoveResourceChunk(id);
        return ids.Length>0;
    }

    /// <summary>Get root volume and total loaded weight for physical placement.</summary>
    public bool TryGetItemLoad(ItemInstance item,out double volume,out double weight) =>
        _containers.TryGetItemLoad(item,out volume,out weight);

    /// <summary>Release an ordinary owned item for physical placement without destroying its stored instance.</summary>
    public bool TryReleaseItemForDrop(EntityId id)
    {
        var character=_currentCharacter;
        var item=_itemStorage.GetItem(id);
        if(character is null||character.IsDead||item is null||!character.OwnsItem(id)||
            !_containers.TryGetItemTree(item,out var tree))return false;
        var ids=tree.Select(entry=>entry.ItemId).ToHashSet();
        if(tree.Any(entry=>!character.OwnsItem(entry.ItemId)||entry.OwnerCharacterId!=character.Id)||
            character.BodyParts.Any(p=>p.WornItems.Any(w=>ids.Contains(w.ItemId))||
                p.HeldItemId is { } held&&held!=id&&ids.Contains(held)))return false;

        if(!_containers.TryExtractForEquipment(character,item))return false;
        while(character.TryReleaseItem(id)) { }
        foreach(var entry in tree)
        {
            character.RemoveOwnedItem(entry.ItemId);
            entry.OwnerCharacterId=null;
            entry.WorldPresence=null;
        }
        _itemStorage.StoreItems(tree);
        return true;
    }

    /// <summary>
    /// Gets the stored item instances for the given character's inventory IDs.
    /// </summary>
    public IReadOnlyList<ItemInstance> GetInventoryItems(Character character)
    {
        if (character == null)
            return [];

        var items = new List<ItemInstance>();
        foreach (var itemId in character.OwnedItemIds)
        {
            var item = _itemStorage.GetItem(itemId);
            if (item != null)
                items.Add(item);
        }
        return items;
    }

    /// <summary>
    /// Gets a single item by ID from the backing store.
    /// </summary>
    public ItemInstance? GetItem(EntityId itemId) => _itemStorage.GetItem(itemId);

    /// <summary>
    /// Adds a <see cref="ResourceChunkEntity"/> to the current character's inventory,
    /// merging with an existing compatible chunk if purity is within ±10%.
    /// Returns <c>false</c> if no current character is set.
    /// </summary>
    public bool AddResourceChunkToCurrentCharacter(ResourceChunkEntity chunk)
    {
        if (_currentCharacter is not {IsDead:false} character||!chunk.IsActive||character.OwnsItem(chunk.Id)||
            !double.IsFinite(chunk.Volume)||chunk.Volume<=0||!double.IsFinite(chunk.Purity)||!double.IsFinite(chunk.Yield))
            return false;
        if(!chunk.HasDensityResolver&&_density is not null)chunk.BindDensityResolver(_density);
        // Try merge-on-pickup with existing resource chunks in inventory
        foreach (var existingId in _currentCharacter.OwnedItemIds)
        {
            if (_currentCharacter.GetResourceChunk(existingId) is { } existing
                && ResourceChunkService.CanMerge(existing, chunk))
            {
                ResourceChunkService.Merge(existing, chunk);
                chunk.IsActive=false;chunk.Position=Spatial.SpatialCoordinate.None;
                return true;
            }
        }

        // No merge — add as new inventory entry
        chunk.Position=Spatial.SpatialCoordinate.None;
        character.AddResourceChunk(chunk);
        return true;
    }

    /// <summary>
    /// Persists the current in-memory character state back to the store.
    /// Updates the existing entry if found, otherwise appends.
    /// </summary>
    public async Task SaveCurrentCharacterAsync(CancellationToken cancellationToken = default)
    {
        // Capture in a local to avoid a race where SetCurrentCharacterLocal(null)
        // clears the field while this async method is awaiting.
        var character = _currentCharacter;
        if (character == null)
            return;

        var doc = await _store.GetAsync(cancellationToken);
        var dto = character.ToDto();

        var index = doc.Characters.FindIndex(c => c.CharacterId == dto.CharacterId);
        if (index >= 0)
            doc.Characters[index] = dto;
        else
            doc.Characters.Add(dto);

        await _store.SaveAsync(doc, cancellationToken);
        System.Diagnostics.Debug.WriteLine($"CharacterService: Saved character '{character.Name}' ({character.Id})");
    }
}

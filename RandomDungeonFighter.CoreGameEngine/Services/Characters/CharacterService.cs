using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Commands;
using RandomDungeonFighter.CoreGameEngine.Commands.Handlers;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Services.Characters;

public sealed class CharacterService
{
    private readonly ICharacterStore _store;
    private readonly ItemStorageService _itemStorage;
    private readonly IDefinitionStore? _definitionStore;
    private readonly PersistenceWriteGate _writeGate;
    private readonly CommandDispatcher _dispatcher;
    private Character? _currentCharacter;

    public Character? CurrentCharacter => _currentCharacter;
    public ItemStorageService ItemStorage => _itemStorage;
    public CommandDispatcher Dispatcher => _dispatcher;

    public CharacterService(ICharacterStore store, ItemStorageService itemStorage, IDefinitionStore? definitionStore = null, PersistenceWriteGate? writeGate = null)
    {
        _store = store;
        _itemStorage = itemStorage;
        _definitionStore = definitionStore;
        _writeGate = writeGate ?? new PersistenceWriteGate();

        var containerService = new ContainerService(itemStorage);
        var inventoryHandler = new InventoryCommandHandler(ResolveCharacter, _itemStorage, containerService);
        var equipmentHandler = new EquipmentCommandHandler(ResolveCharacter);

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
        return doc.Characters.Select(dto => dto.ToDomain(_definitionStore)).ToList();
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
        _currentCharacter = character;
        PersistCurrentCharacterIdAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Sets the in-memory current character without triggering a fire-and-forget persist.
    /// Use this when the caller will explicitly save the document afterwards to avoid
    /// a race condition where the fire-and-forget save overwrites a later save.
    /// </summary>
    public void SetCurrentCharacterLocal(Character? character)
    {
        _currentCharacter = character;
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
                var first = doc.Characters[0].ToDomain(_definitionStore);
                _currentCharacter = first;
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
            _currentCharacter = dto.ToDomain(_definitionStore);
            System.Diagnostics.Debug.WriteLine($"CharacterService: Restored current character '{_currentCharacter.Name}'");
        }
        else if (doc.Characters.Count > 0)
        {
            var first = doc.Characters[0].ToDomain(_definitionStore);
            _currentCharacter = first;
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
    /// <summary>
    /// Severed body parts picked up from the world (runtime only; not persisted yet).
    /// </summary>
    public IReadOnlyList<HeldBodyPart> GetHeldBodyPartsForCurrentCharacter()
    {
        return _currentCharacter?.HeldBodyParts ?? Array.Empty<HeldBodyPart>();
    }

    /// <summary>
    /// Drops a held body part back into the world via <see cref="WorldDropService"/>.
    /// </summary>
    public bool TryDropHeldBodyPartAt(int index, WorldDropService dropService, DropActorContext actorContext)
    {
        if (_currentCharacter is null || dropService is null)
            return false;

        if (index < 0 || index >= _currentCharacter.HeldBodyParts.Count)
            return false;

        var part = _currentCharacter.HeldBodyParts[index];
        dropService.DropBodyPart(
            part.PartType,
            part.PickupMassKg > 0 ? part.PickupMassKg : part.Mass,
            new DefinitionId(string.IsNullOrWhiteSpace(part.SpeciesId) ? "unknown" : part.SpeciesId),
            part.PrimaryMaterialId,
            actorContext);
        return _currentCharacter.RemoveHeldBodyPartAt(index);
    }

    public bool AddResourceChunkToCurrentCharacter(ResourceChunkEntity chunk)
    {
        if (_currentCharacter == null)
            return false;

        // Try merge-on-pickup with existing resource chunks in inventory
        foreach (var existingId in _currentCharacter.OwnedItemIds)
        {
            if (_currentCharacter.GetResourceChunk(existingId) is { } existing
                && ResourceChunkService.CanMerge(existing, chunk))
            {
                ResourceChunkService.Merge(existing, chunk);
                return true;
            }
        }

        // No merge — add as new inventory entry
        _currentCharacter.AddResourceChunk(chunk);
        return true;
    }

    /// <summary>
    /// Persists the current in-memory character state back to the store.
    /// Updates the existing entry if found, otherwise appends.
    /// </summary>
    public async Task SaveCurrentCharacterAsync(CancellationToken cancellationToken = default)
    {
        var character = _currentCharacter;
        if (character == null)
            return;

        await _writeGate.RunAsync(async () =>
        {
            var doc = await _store.GetAsync(cancellationToken);
            var dto = character.ToDto();

            var index = doc.Characters.FindIndex(c => c.CharacterId == dto.CharacterId);
            if (index >= 0)
                doc.Characters[index] = dto;
            else
                doc.Characters.Add(dto);

            await _store.SaveAsync(doc, cancellationToken);
            System.Diagnostics.Debug.WriteLine($"CharacterService: Saved character '{character.Name}' ({character.Id})");
        }, cancellationToken);
    }
}

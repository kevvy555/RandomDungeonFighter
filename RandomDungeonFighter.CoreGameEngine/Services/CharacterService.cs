using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.Services;

public sealed class CharacterService
{
    private readonly ICharacterStore _store;
    private readonly ItemStorageService _itemStorage;
    private Character? _currentCharacter;

    public Character? CurrentCharacter => _currentCharacter;
    public ItemStorageService ItemStorage => _itemStorage;

    public CharacterService(ICharacterStore store, ItemStorageService itemStorage)
    {
        _store = store;
        _itemStorage = itemStorage;
    }

    public async Task<bool> AnyCharactersAsync(CancellationToken cancellationToken = default)
    {
        var doc = await _store.GetAsync(cancellationToken);
        return doc.Characters.Count > 0;
    }

    public async Task<List<Character>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var doc = await _store.GetAsync(cancellationToken);
        return doc.Characters.ToList();
    }

    public async Task<Character> CreateAsync(string name, CancellationToken cancellationToken = default)
    {
        var doc = await _store.GetAsync(cancellationToken);

        var created = new Character
        {
            Id = Guid.NewGuid(),
            Name = name
        };

        doc.Characters.Add(created);
        await _store.SaveAsync(doc, cancellationToken);
        return created;
    }

    public void SetCurrentCharacter(Character? character)
    {
        _currentCharacter = character;
    }

    public Character? GetCurrentCharacter()
    {
        return _currentCharacter;
    }

    public bool AddItemToInventory(EntityId itemId)
    {
        if (_currentCharacter == null)
            return false;

        if (_currentCharacter.InventoryItemIds.Contains(itemId))
            return false;

        _currentCharacter.InventoryItemIds.Add(itemId);
        return true;
    }

    public bool RemoveItemFromInventory(EntityId itemId)
    {
        if (_currentCharacter == null)
            return false;

        return _currentCharacter.InventoryItemIds.Remove(itemId);
    }

    /// <summary>
    /// Stores a finalized item and assigns it to the current character's inventory.
    /// Returns false if no current character is set.
    /// </summary>
    public bool StoreItemForCurrentCharacter(ItemInstance item)
    {
        _itemStorage.StoreItem(item);

        if (_currentCharacter == null)
            return false;

        item.OwnerCharacterId = new EntityId(_currentCharacter.Id);
        AddItemToInventory(item.ItemId);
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
        foreach (var itemId in character.InventoryItemIds)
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
}

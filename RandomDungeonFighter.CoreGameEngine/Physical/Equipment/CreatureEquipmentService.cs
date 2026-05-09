using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Generation;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Stores generated items in <see cref="ItemStorageService"/> and equips them
/// on any <see cref="CreatureEntity"/> using registered <see cref="IEquipStrategy"/>
/// implementations. Works with any creature type (monsters, players, NPCs).
/// </summary>
public sealed class CreatureEquipmentService
{
    private readonly ItemStorageService _itemStorage;
    private readonly IReadOnlyList<IEquipStrategy> _strategies;

    public CreatureEquipmentService(
        ItemStorageService itemStorage,
        IReadOnlyList<IEquipStrategy> strategies)
    {
        _itemStorage = itemStorage ?? throw new ArgumentNullException(nameof(itemStorage));
        _strategies = strategies ?? throw new ArgumentNullException(nameof(strategies));
    }

    public CreatureEquipmentService(ItemStorageService itemStorage, params IEquipStrategy[] strategies)
        : this(itemStorage, (IReadOnlyList<IEquipStrategy>)strategies)
    {
    }

    /// <summary>
    /// Stores each generated item and equips it on the creature using the first
    /// matching <see cref="IEquipStrategy"/>. Items that fail to equip are removed
    /// from storage.
    /// </summary>
    public void EquipGeneratedItems(
        CreatureEntity creature,
        IReadOnlyList<GeneratedItem> generatedItems,
        SpeciesDefinition? speciesDef = null)
    {
        foreach (var generated in generatedItems)
        {
            var strategy = FindStrategy(generated);
            if (strategy is null)
                continue;

            _itemStorage.StoreItem(generated.Item);

            if (!strategy.Equip(creature, generated.Item, generated.Request, speciesDef))
            {
                _itemStorage.RemoveItem(generated.Item.ItemId);
            }
        }
    }

    private IEquipStrategy? FindStrategy(GeneratedItem generated)
    {
        foreach (var strategy in _strategies)
        {
            if (strategy.CanHandle(generated.Item, generated.Request))
                return strategy;
        }
        return null;
    }
}

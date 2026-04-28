using RandomDungeonFighter.CoreGameEngine.Items.Generation;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Defines how a generated item is attached to a <see cref="CreatureEntity"/>.
/// Each implementation handles a specific item category (weapons, armour, etc.).
/// </summary>
public interface IEquipStrategy
{
    /// <summary>
    /// Returns <see langword="true"/> if this strategy can handle the given item/request pair.
    /// </summary>
    bool CanHandle(ItemInstance item, ItemGenerationRequest request);

    /// <summary>
    /// Equips the item on the creature. The item has already been stored in
    /// <see cref="Services.ItemStorageService"/> before this is called.
    /// Returns <see langword="true"/> on success.
    /// </summary>
    bool Equip(CreatureEntity creature, ItemInstance item, ItemGenerationRequest request,
        SpeciesDefinition? speciesDef);
}

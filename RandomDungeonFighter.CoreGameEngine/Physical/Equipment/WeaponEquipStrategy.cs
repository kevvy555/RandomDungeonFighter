using RandomDungeonFighter.CoreGameEngine.Items.Generation;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Equips a weapon by placing it in the creature's first available hand
/// via <see cref="CreatureEntity.TryHoldItem"/>.
/// </summary>
public sealed class WeaponEquipStrategy : IEquipStrategy
{
    public bool CanHandle(ItemInstance item, ItemGenerationRequest request)
    {
        return request.AssemblyMode is ItemAssemblyMode.WeaponSingleHead
            or ItemAssemblyMode.WeaponDualHead;
    }

    public bool Equip(CreatureEntity creature, ItemInstance item, ItemGenerationRequest request,
        SpeciesDefinition? speciesDef)
    {
        return creature.TryHoldItem(item.ItemId);
    }
}

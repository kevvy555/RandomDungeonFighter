using RandomDungeonFighter.CoreGameEngine.Items.Generation;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Attaches generated container items to a creature's inventory ownership list.
/// Containers are owned items (not directly held/worn by body slot).
/// </summary>
public sealed class ContainerEquipStrategy : IEquipStrategy
{
    public bool CanHandle(ItemInstance item, ItemGenerationRequest request)
    {
        return request.AssemblyMode == ItemAssemblyMode.SinglePart &&
               request.TargetBodyPartType is null &&
               item.Parts.TryGetValue(item.RootPartId, out var rootPart) &&
               rootPart.Compartment is not null;
    }

    public bool Equip(CreatureEntity creature, ItemInstance item, ItemGenerationRequest request,
        SpeciesDefinition? speciesDef)
    {
        creature.AddOwnedItem(item.ItemId);
        return true;
    }
}

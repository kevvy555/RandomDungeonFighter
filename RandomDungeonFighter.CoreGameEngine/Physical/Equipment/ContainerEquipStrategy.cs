using System;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Generation;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Equips generated container items onto the first valid body slot from part definitions.
/// </summary>
public sealed class ContainerEquipStrategy : IEquipStrategy
{
    private readonly IDefinitionStore _definitionStore;
    private readonly EquipService _equipService;

    public ContainerEquipStrategy(IDefinitionStore definitionStore, EquipService equipService)
    {
        _definitionStore = definitionStore ?? throw new ArgumentNullException(nameof(definitionStore));
        _equipService = equipService ?? throw new ArgumentNullException(nameof(equipService));
        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(_equipService);
    }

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
        item.IsWearable = true;
        creature.AddOwnedItem(item.ItemId);

        if (speciesDef?.WearCapabilities is null
            || !ContainerWearSlots.TryGetWearSlots(item, _definitionStore, out var slots)
            || !item.Parts.TryGetValue(item.RootPartId, out var rootPart))
            return true;

        var materialCategory = ResolveMaterialCategory(rootPart.MaterialId);
        creature.TryWearItemOnFirstAvailableBodyPart(
            item,
            slots,
            _equipService,
            speciesDef.WearCapabilities,
            materialCategory,
            out _);

        return true;
    }

    private string ResolveMaterialCategory(RandomDungeonFighter.CoreGameEngine.Items.Common.DefinitionId materialId)
    {
        if (_definitionStore.TryGetMaterial(materialId, out var matDef))
        {
            return matDef.CategoryGroup switch
            {
                RandomDungeonFighter.CoreGameEngine.Items.Materials.MaterialCategoryGroup.LightLayer => "Cloth",
                RandomDungeonFighter.CoreGameEngine.Items.Materials.MaterialCategoryGroup.MediumLayer => "Leather",
                RandomDungeonFighter.CoreGameEngine.Items.Materials.MaterialCategoryGroup.HeavyLayer => "Metal",
                _ => "Cloth"
            };
        }

        return "Cloth";
    }
}

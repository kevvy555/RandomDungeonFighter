using System;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Generation;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Equips an armour item on the creature's matching body part via <see cref="EquipService"/>,
/// then builds armour coverage via <see cref="ArmourCoverageBuilder"/>.
/// </summary>
public sealed class ArmourEquipStrategy : IEquipStrategy
{
    private readonly IDefinitionStore _defs;
    private readonly EquipService _equipService;
    private readonly ArmourCoverageBuilder _armourCoverageBuilder;

    public ArmourEquipStrategy(IDefinitionStore defs, EquipService equipService)
    {
        _defs = defs ?? throw new ArgumentNullException(nameof(defs));
        _equipService = equipService ?? throw new ArgumentNullException(nameof(equipService));
        _armourCoverageBuilder = new ArmourCoverageBuilder(defs);
    }

    public bool CanHandle(ItemInstance item, ItemGenerationRequest request)
    {
        return request.AssemblyMode == ItemAssemblyMode.SinglePart && request.IsWearable;
    }

    public bool Equip(CreatureEntity creature, ItemInstance item, ItemGenerationRequest request,
        SpeciesDefinition? speciesDef)
    {
        if (request.TargetBodyPartType is null)
            return false;

        var targetPart = FindFirstBodyPart(creature, request.TargetBodyPartType.Value);
        if (targetPart is null)
            return false;

        var materialCategory = request.MaterialCategory ?? ResolveMaterialCategoryFromItem(item);

        var result = _equipService.Equip(
            targetPart,
            item.ItemId,
            item.RootPartId,
            materialCategory,
            speciesDef?.WearCapabilities);

        if (!result.Success)
            return false;

        _armourCoverageBuilder.BuildCoverage(item, targetPart);
        return true;
    }

    private static BodyPartComponent? FindFirstBodyPart(CreatureEntity creature, BodyPartType partType)
    {
        foreach (var part in creature.BodyParts)
        {
            if (part.PartType == partType && !part.IsSevered && part.ParentBodyPartId is null)
                return part;
        }
        return null;
    }

    private string ResolveMaterialCategoryFromItem(ItemInstance armourItem)
    {
        if (!armourItem.Parts.TryGetValue(armourItem.RootPartId, out var rootPart))
            return "Metal";

        if (_defs.TryGetMaterial(rootPart.MaterialId, out var matDef))
        {
            return matDef.CategoryGroup switch
            {
                MaterialCategoryGroup.LightLayer => "Cloth",
                MaterialCategoryGroup.MediumLayer => "Leather",
                MaterialCategoryGroup.HeavyLayer => "Metal",
                _ => "Metal"
            };
        }

        return "Metal";
    }
}

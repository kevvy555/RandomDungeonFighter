using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Maps single-part armour item root definitions to the <see cref="BodyPartType"/> they cover.
/// Shared by monster armour generation, arena layering, and player inventory equip.
/// </summary>
public static class ArmourPartEquipBinding
{
    private static readonly Dictionary<string, BodyPartType> PartIdToBodyType =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["armour_chestplate"] = BodyPartType.Torso,
            ["armour_helmet"] = BodyPartType.Head,
            ["armour_pauldron"] = BodyPartType.UpperArm,
            ["armour_gauntlet"] = BodyPartType.LowerArm,
            ["armour_greave"] = BodyPartType.UpperLeg,
            ["armour_boot"] = BodyPartType.Foot,
        };

    /// <summary>
    /// Returns the body region an armour structural part is worn on, if known.
    /// </summary>
    public static bool TryResolveBodyPartType(DefinitionId armourPartDefinitionId, out BodyPartType bodyPartType)
    {
        if (PartIdToBodyType.TryGetValue(armourPartDefinitionId.Value, out bodyPartType))
            return true;

        bodyPartType = default;
        return false;
    }

    /// <summary>
    /// Wires <see cref="EquipService.LayerConfigResolver"/> for standard cloth / leather / metal
    /// slot costs and inner-to-outer ordering (see <see cref="WearLayerConfig"/>).
    /// </summary>
    public static void ApplyStandardWearLayerResolver(EquipService equipService)
    {
        ArgumentNullException.ThrowIfNull(equipService);
        equipService.LayerConfigResolver = static category => category switch
        {
            "Cloth" => WearLayerConfig.Light,
            "Leather" => WearLayerConfig.Medium,
            "Metal" => WearLayerConfig.Heavy,
            _ => null
        };
    }
}

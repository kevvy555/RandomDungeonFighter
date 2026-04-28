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
            ["armour_mantle"] = BodyPartType.Shoulder,
            ["armour_greave_lower"] = BodyPartType.LowerLeg,
            ["armour_hand_wrap"] = BodyPartType.Hand,
            ["armour_finger_wrap"] = BodyPartType.Finger,
        };

    public static bool TryResolveBodyPartType(DefinitionId armourPartDefinitionId, out BodyPartType bodyPartType)
    {
        if (PartIdToBodyType.TryGetValue(armourPartDefinitionId.Value, out bodyPartType))
            return true;

        bodyPartType = default;
        return false;
    }

    /// <summary>
    /// Root part definition for a body slot and wear layer (<see cref="ArenaArmourConfig"/> labels: Cloth, Leather, Metal).
    /// Layer still controls wear ordering/cost; base blueprint ids are shared and material picks
    /// define the final visual/weight characteristics.
    /// </summary>
    public static DefinitionId ResolveArmourPartDefinitionId(BodyPartType bodyPartType, string layerLabel)
    {
        return ResolvePart(bodyPartType);
    }

    private static DefinitionId ResolvePart(BodyPartType bodyPartType) =>
        bodyPartType switch
        {
            BodyPartType.Torso => new DefinitionId("armour_chestplate"),
            BodyPartType.Head => new DefinitionId("armour_helmet"),
            BodyPartType.Shoulder => new DefinitionId("armour_mantle"),
            BodyPartType.UpperArm => new DefinitionId("armour_pauldron"),
            BodyPartType.LowerArm => new DefinitionId("armour_gauntlet"),
            BodyPartType.Hand => new DefinitionId("armour_hand_wrap"),
            BodyPartType.Finger => new DefinitionId("armour_finger_wrap"),
            BodyPartType.UpperLeg => new DefinitionId("armour_greave"),
            BodyPartType.LowerLeg => new DefinitionId("armour_greave_lower"),
            BodyPartType.Foot => new DefinitionId("armour_boot"),
            _ => new DefinitionId("armour_chestplate")
        };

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

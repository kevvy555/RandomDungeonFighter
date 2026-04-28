using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.Items.Generation;

/// <summary>
/// Produces armour generation requests for a standard set of body slots.
/// Each slot has a 50% chance of being included. Layer (Cloth/Leather/Metal)
/// and material are chosen randomly per slot.
/// </summary>
public sealed class ArmourGenerationProfile : IItemGenerationProfile
{
    private static readonly BodyPartType[] ArmourSlots =
    [
        BodyPartType.Torso,
        BodyPartType.Head,
        BodyPartType.Shoulder,
        BodyPartType.UpperArm,
        BodyPartType.LowerArm,
        BodyPartType.Hand,
        BodyPartType.Finger,
        BodyPartType.UpperLeg,
        BodyPartType.LowerLeg,
        BodyPartType.Foot,
    ];

    private static readonly string[] LayerChoices = ["Cloth", "Leather", "Metal"];

    private static readonly string[] MetalMaterials = ["mat_iron", "mat_copper", "mat_bronze"];
    private const string DefaultMaterial = "mat_iron";

    /// <summary>Per-slot generation chance (0-1). Defaults to 0.5.</summary>
    public double SlotChance { get; init; } = 0.5;

    public IReadOnlyList<ItemGenerationRequest> CreateRequests(Random rng, IDefinitionStore defs)
    {
        var results = new List<ItemGenerationRequest>();

        foreach (var slot in ArmourSlots)
        {
            if (rng.NextDouble() > SlotChance)
                continue;

            var layer = LayerChoices[rng.Next(LayerChoices.Length)];
            var defId = ArmourPartEquipBinding.ResolveArmourPartDefinitionId(slot, layer);
            var materialId = PickMaterialForLayer(layer, rng, defs);

            if (!defs.TryGetPart(defId, out _))
                continue;

            var mq = 50 + rng.Next(51);

            results.Add(new ItemGenerationRequest
            {
                AssemblyMode = ItemAssemblyMode.SinglePart,
                RootPartDefinitionId = defId,
                MaterialId = materialId,
                MQ = mq,
                AQ = 50,
                TargetBodyPartType = slot,
                MaterialCategory = layer,
                IsWearable = true,
            });
        }

        return results;
    }

    private static DefinitionId PickMaterialForLayer(string layer, Random rng, IDefinitionStore defs)
    {
        return layer switch
        {
            "Cloth" => TryMaterial("mat_cloth", defs),
            "Leather" => TryMaterial("mat_leather", defs),
            _ => PickMetalMaterial(rng, defs),
        };
    }

    private static DefinitionId TryMaterial(string materialId, IDefinitionStore defs)
    {
        var defId = new DefinitionId(materialId);
        return defs.TryGetMaterial(defId, out _) ? defId : new DefinitionId(DefaultMaterial);
    }

    private static DefinitionId PickMetalMaterial(Random rng, IDefinitionStore defs)
    {
        var id = MetalMaterials[rng.Next(MetalMaterials.Length)];
        var defId = new DefinitionId(id);
        return defs.TryGetMaterial(defId, out _) ? defId : new DefinitionId(DefaultMaterial);
    }
}

using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>
/// Generates random armour sets for monsters using the Parts system.
/// Each armour piece is a single-part <see cref="ItemInstance"/> stored in
/// <see cref="ItemStorageService"/> and equipped on the monster's body parts
/// via <see cref="EquipService"/>.
/// <para>
/// Follows the same pattern as <see cref="MonsterWeaponGenerator"/>:
/// generated at dungeon creation, stored per dungeon.
/// </para>
/// </summary>
public sealed class MonsterArmourGenerator
{
    /// <summary>
    /// Maps armour part definition IDs to the body part type they are worn on.
    /// </summary>
    private static readonly (string PartId, BodyPartType BodyPart)[] ArmourSlots =
    [
        ("armour_chestplate", BodyPartType.Torso),
        ("armour_helmet", BodyPartType.Head),
        ("armour_pauldron", BodyPartType.UpperArm),
        ("armour_gauntlet", BodyPartType.LowerArm),
        ("armour_greave", BodyPartType.UpperLeg),
        ("armour_boot", BodyPartType.Foot),
    ];

    private static readonly string[] ArmourMaterials =
    [
        "mat_iron",
        "mat_copper",
        "mat_bronze",
    ];

    private static readonly string DefaultMaterial = "mat_iron";

    private readonly IDefinitionStore _defs;
    private readonly ItemStorageService _itemStorage;
    private readonly EquipService _equipService;
    private readonly ArmourCoverageBuilder _armourCoverageBuilder;
    private readonly Random _rng;

    public MonsterArmourGenerator(
        IDefinitionStore defs,
        ItemStorageService itemStorage,
        EquipService equipService,
        int seed)
    {
        _defs = defs;
        _itemStorage = itemStorage;
        _equipService = equipService;
        _armourCoverageBuilder = new ArmourCoverageBuilder(defs);
        _rng = new Random(seed);
    }

    /// <summary>
    /// Generates a random armour set for the given monster, stores each piece in
    /// item storage, and equips them on the matching body parts.
    /// Each armour slot has a random chance to be generated (50%).
    /// </summary>
    public void GenerateAndEquip(MonsterInstance monster, SpeciesDefinition? speciesDef = null)
    {
        var wearCaps = speciesDef?.WearCapabilities;

        foreach (var (partId, bodyPartType) in ArmourSlots)
        {
            // 50% chance per slot — monsters don't always have full armour
            if (_rng.NextDouble() > 0.5)
                continue;

            var armourItem = GenerateArmourPiece(partId, monster.Id);
            if (armourItem is null)
                continue;

            // Find the first matching body part of this type
            var targetPart = FindFirstBodyPart(monster, bodyPartType);
            if (targetPart is null)
                continue;

            _itemStorage.StoreItem(armourItem);

            var materialCategory = ResolveMaterialCategoryString(armourItem);

            var result = _equipService.Equip(
                targetPart,
                armourItem.ItemId,
                armourItem.RootPartId,
                materialCategory,
                wearCaps);

            if (!result.Success)
            {
                // Could not equip — remove from storage
                _itemStorage.RemoveItem(armourItem.ItemId);
            }
            else
            {
                _armourCoverageBuilder.BuildCoverage(armourItem, targetPart);
            }
        }
    }

    // ── Private Helpers ─────────────────────────────────────────────────

    private ItemInstance? GenerateArmourPiece(string armourPartId, EntityId ownerId)
    {
        var defId = new DefinitionId(armourPartId);
        if (!_defs.TryGetPart(defId, out var partDef))
            return null;

        var materialId = PickMaterial();
        var mq = 50 + _rng.Next(51); // 50–100

        var rootPartId = EntityId.New();
        var rootPart = new ItemPartComponent(
            rootPartId,
            defId,
            materialId,
            mq,
            aq: 50,
            Transform3D.From2D(new Transform2D(0, 0, 0, 1, 1)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: partDef.DefaultWidth,
            height: partDef.DefaultHeight,
            depth: partDef.DefaultDepth);

        var itemId = EntityId.New();
        var item = new ItemInstance(
            new SchemaVersion(1),
            _defs.DefinitionVersion,
            itemId,
            rootPartId);

        item.Parts[rootPartId] = rootPart;
        item.OwnerCharacterId = ownerId;
        item.LifecycleState = ItemLifecycleState.Finalized;
        item.IsWearable = true;
        item.Name = $"{partDef.DisplayName}";

        return item;
    }

    private DefinitionId PickMaterial()
    {
        var id = ArmourMaterials[_rng.Next(ArmourMaterials.Length)];
        var defId = new DefinitionId(id);

        if (_defs.TryGetMaterial(defId, out _))
            return defId;

        return new DefinitionId(DefaultMaterial);
    }

    private static BodyPartComponent? FindFirstBodyPart(MonsterInstance monster, BodyPartType partType)
    {
        foreach (var part in monster.BodyParts)
        {
            if (part.PartType == partType && !part.IsSevered && part.ParentBodyPartId is null)
                return part;
        }
        return null;
    }

    private string ResolveMaterialCategoryString(ItemInstance armourItem)
    {
        // Resolve the material category group for the item's material
        var rootPart = armourItem.Parts[armourItem.RootPartId];
        if (_defs.TryGetMaterial(rootPart.MaterialId, out var matDef))
        {
            return matDef.CategoryGroup switch
            {
                Items.Materials.MaterialCategoryGroup.LightLayer => "Cloth",
                Items.Materials.MaterialCategoryGroup.MediumLayer => "Leather",
                Items.Materials.MaterialCategoryGroup.HeavyLayer => "Metal",
                _ => "Metal"
            };
        }
        return "Metal";
    }
}

using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>
/// Generates random weapons for monsters using the Parts system (PartInstance + ItemInstance).
/// Each weapon consists of a structural root part (handle/pole) and a finishing part (blade/head).
/// The weapon is stored in <see cref="ItemStorageService"/> and equipped on the monster's MainHand slot.
/// </summary>
public sealed class MonsterWeaponGenerator
{
    private static readonly string[] StructuralPartIds =
    [
        "struct_pole_short",
        "struct_pole_long",
        "struct_handle"
    ];

    private static readonly string[] FinishingPartIds =
    [
        "finish_blade_short",
        "finish_blade_long",
        "finish_axe_head",
        "finish_spear_point"
    ];

    private static readonly string[] WeaponMaterials =
    [
        "mat_iron",
        "mat_copper",
        "mat_bronze"
    ];

    private static readonly string DefaultMaterial = "mat_iron";

    private readonly IDefinitionStore _defs;
    private readonly ItemStorageService _itemStorage;
    private readonly Random _rng;

    public MonsterWeaponGenerator(IDefinitionStore defs, ItemStorageService itemStorage, int seed)
    {
        _defs = defs;
        _itemStorage = itemStorage;
        _rng = new Random(seed);
    }

    /// <summary>
    /// Generates a random weapon for the given monster, stores it in item storage,
    /// and equips it in the monster's MainHand slot.
    /// </summary>
    public void GenerateAndEquip(MonsterInstance monster)
    {
        var weapon = GenerateWeapon(monster.Id);
        if (weapon is null)
            return;

        _itemStorage.StoreItem(weapon);
        monster.Equipment.Equip(EquipmentSlot.MainHand, weapon.ItemId);
    }

    /// <summary>
    /// Creates a random weapon ItemInstance with a structural root part and a finishing part.
    /// </summary>
    private ItemInstance? GenerateWeapon(EntityId ownerId)
    {
        // Pick random structural + finishing parts
        var structId = StructuralPartIds[_rng.Next(StructuralPartIds.Length)];
        var finishId = FinishingPartIds[_rng.Next(FinishingPartIds.Length)];

        var structDefId = new DefinitionId(structId);
        var finishDefId = new DefinitionId(finishId);

        if (!_defs.TryGetPart(structDefId, out var structDef) ||
            !_defs.TryGetPart(finishDefId, out var finishDef))
        {
            return null;
        }

        // Pick a material (fall back to default if none found)
        var materialId = PickMaterial();

        // Random material quality (50-100)
        var mq = 50 + _rng.Next(51);

        // Create root structural part
        var rootPartId = EntityId.New();
        var rootPart = new ItemPartComponent(
            rootPartId,
            structDefId,
            materialId,
            mq,
            aq: 50,
            Transform3D.From2D(new Transform2D(0, 0, 0, 1, 1)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: structDef.DefaultWidth,
            height: structDef.DefaultHeight,
            depth: structDef.DefaultDepth);

        // Create finishing part (positioned at top of structural part)
        var finishPartId = EntityId.New();
        var finishPart = new ItemPartComponent(
            finishPartId,
            finishDefId,
            materialId,
            mq,
            aq: 50,
            Transform3D.From2D(new Transform2D(0, -(structDef.DefaultHeight * 0.5 + finishDef.DefaultHeight * 0.3), 0, 1, 1)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: finishDef.DefaultWidth,
            height: finishDef.DefaultHeight,
            depth: finishDef.DefaultDepth);

        // Build the ItemInstance
        var itemId = EntityId.New();
        var item = new ItemInstance(
            new SchemaVersion(1),
            _defs.DefinitionVersion,
            itemId,
            rootPartId);

        item.Parts[rootPartId] = rootPart;
        item.Parts[finishPartId] = finishPart;

        // Connect finishing part to structural part's first Major anchor
        string? anchorSlot = null;
        foreach (var anchor in structDef.Anchors)
        {
            if (anchor.Kind == AnchorKind.Major)
            {
                anchorSlot = anchor.AnchorSlotId;
                break;
            }
        }

        item.Connections.Add(new ConnectionInstance(
            rootPartId,
            finishPartId,
            AnchorKind.Major,
            anchorSlot));

        item.OwnerCharacterId = ownerId;
        item.LifecycleState = ItemLifecycleState.Finalized;
        item.Name = $"{finishDef.DisplayName} on {structDef.DisplayName}";

        return item;
    }

    /// <summary>
    /// Picks a random material ID from the known weapon materials, falling back to default.
    /// </summary>
    private DefinitionId PickMaterial()
    {
        var id = WeaponMaterials[_rng.Next(WeaponMaterials.Length)];
        var defId = new DefinitionId(id);

        // Verify it exists; fall back to default
        if (_defs.TryGetMaterial(defId, out _))
            return defId;

        return new DefinitionId(DefaultMaterial);
    }
}

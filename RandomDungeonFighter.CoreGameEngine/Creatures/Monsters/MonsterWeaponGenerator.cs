using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

/// <summary>
/// Generates random weapons for monsters using the Parts system (PartInstance + ItemInstance).
/// Each weapon consists of a structural root part (handle/pole) and one or two finishing parts
/// (blade/head). When the structural part has two Major anchors, there is a chance the weapon
/// is dual-headed (a finishing part on each end). The weapon is stored in
/// <see cref="ItemStorageService"/> and equipped on the monster's MainHand slot.
/// </summary>
public sealed class MonsterWeaponGenerator
{
    /// <summary>Probability (0-1) that a weapon will be dual-headed when the structural part allows it.</summary>
    private const double DualHeadChance = 0.25;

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
        "finish_spear_point",
        "finish_hammer_head",
        "finish_mace_head"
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
        monster.TryHoldItem(weapon.ItemId);
    }

    /// <summary>
    /// Creates a random weapon ItemInstance with a structural root part and one or two finishing parts.
    /// When the structural part has two or more Major anchors, there is a <see cref="DualHeadChance"/>
    /// probability of producing a dual-headed weapon (e.g. double-bladed staff, hammer-axe).
    /// </summary>
    private ItemInstance? GenerateWeapon(EntityId ownerId)
    {
        // Pick random structural part
        var structId = StructuralPartIds[_rng.Next(StructuralPartIds.Length)];
        var structDefId = new DefinitionId(structId);

        if (!_defs.TryGetPart(structDefId, out var structDef))
            return null;

        // Collect Major anchor slots on the structural part
        var majorAnchors = new List<string>();
        foreach (var anchor in structDef.Anchors)
        {
            if (anchor.Kind == AnchorKind.Major)
                majorAnchors.Add(anchor.AnchorSlotId);
        }

        if (majorAnchors.Count == 0)
            return null;

        bool dualHead = majorAnchors.Count >= 2 && _rng.NextDouble() < DualHeadChance;

        // Pick finishing part(s)
        var finishId1 = FinishingPartIds[_rng.Next(FinishingPartIds.Length)];
        var finishDefId1 = new DefinitionId(finishId1);
        if (!_defs.TryGetPart(finishDefId1, out var finishDef1))
            return null;

        DefinitionId? finishDefId2 = null;
        PartDef? finishDef2 = null;
        if (dualHead)
        {
            var finishId2 = FinishingPartIds[_rng.Next(FinishingPartIds.Length)];
            finishDefId2 = new DefinitionId(finishId2);
            if (!_defs.TryGetPart(finishDefId2.Value, out finishDef2))
                dualHead = false; // fall back to single-head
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

        // Create primary finishing part (positioned at top of structural part)
        var finishPartId1 = EntityId.New();
        var finishPart1 = new ItemPartComponent(
            finishPartId1,
            finishDefId1,
            materialId,
            mq,
            aq: 50,
            Transform3D.From2D(new Transform2D(0, -(structDef.DefaultHeight * 0.5 + finishDef1.DefaultHeight * 0.3), 0, 1, 1)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: finishDef1.DefaultWidth,
            height: finishDef1.DefaultHeight,
            depth: finishDef1.DefaultDepth);

        // Build the ItemInstance
        var itemId = EntityId.New();
        var item = new ItemInstance(
            new SchemaVersion(1),
            _defs.DefinitionVersion,
            itemId,
            rootPartId);

        item.Parts[rootPartId] = rootPart;
        item.Parts[finishPartId1] = finishPart1;

        // Connect primary finishing part to first Major anchor
        item.Connections.Add(new ConnectionInstance(
            rootPartId,
            finishPartId1,
            AnchorKind.Major,
            majorAnchors[0]));

        // Dual-head: attach a second finishing part to the second Major anchor
        if (dualHead && finishDef2 is not null && finishDefId2 is not null)
        {
            var finishPartId2 = EntityId.New();
            var finishPart2 = new ItemPartComponent(
                finishPartId2,
                finishDefId2.Value,
                materialId,
                mq,
                aq: 50,
                Transform3D.From2D(new Transform2D(0, structDef.DefaultHeight * 0.5 + finishDef2.DefaultHeight * 0.3, 0, 1, 1)),
                new DurabilityState(1.0),
                new InstabilityState(0),
                width: finishDef2.DefaultWidth,
                height: finishDef2.DefaultHeight,
                depth: finishDef2.DefaultDepth);

            item.Parts[finishPartId2] = finishPart2;
            item.Connections.Add(new ConnectionInstance(
                rootPartId,
                finishPartId2,
                AnchorKind.Major,
                majorAnchors[1]));

            item.Name = $"{finishDef1.DisplayName} & {finishDef2.DisplayName} on {structDef.DisplayName}";
        }
        else
        {
            item.Name = $"{finishDef1.DisplayName} on {structDef.DisplayName}";
        }

        item.OwnerCharacterId = ownerId;
        item.LifecycleState = ItemLifecycleState.Finalized;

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

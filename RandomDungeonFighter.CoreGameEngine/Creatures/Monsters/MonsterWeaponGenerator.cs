using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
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

    private const int DefaultMonsterAq = 50;

    private readonly IDefinitionStore _defs;
    private readonly ItemStorageService _itemStorage;
    private readonly Random _rng;
    private readonly IReadOnlyList<DefinitionId> _weaponMaterialCandidates;
    private readonly IReadOnlyList<DefinitionId> _structuralPartCandidates;
    private readonly IReadOnlyList<DefinitionId> _finishingPartCandidates;

    /// <param name="weaponMaterialCandidates">
    /// Materials to pick from (e.g. from <see cref="WeaponMaterialCandidates"/>).
    /// If empty, <see cref="GenerateAndEquip"/> will not create a weapon.
    /// </param>
    public MonsterWeaponGenerator(
        IDefinitionStore defs,
        ItemStorageService itemStorage,
        int seed,
        IReadOnlyList<DefinitionId> structuralPartCandidates,
        IReadOnlyList<DefinitionId> finishingPartCandidates,
        IReadOnlyList<DefinitionId> weaponMaterialCandidates)
    {
        _defs = defs;
        _itemStorage = itemStorage;
        _rng = new Random(seed);
        _structuralPartCandidates = structuralPartCandidates ?? Array.Empty<DefinitionId>();
        _finishingPartCandidates = finishingPartCandidates ?? Array.Empty<DefinitionId>();
        _weaponMaterialCandidates = weaponMaterialCandidates ?? Array.Empty<DefinitionId>();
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
        if (_weaponMaterialCandidates.Count == 0 ||
            _structuralPartCandidates.Count == 0 ||
            _finishingPartCandidates.Count == 0)
            return null;

        var materialId = PickMaterial();
        if (materialId is null)
            return null;

        var structDefId = _structuralPartCandidates[_rng.Next(_structuralPartCandidates.Count)];

        if (!_defs.TryGetPart(structDefId, out var structDef))
            return null;

        var majorAnchors = new List<string>();
        foreach (var anchor in structDef.Anchors)
        {
            if (anchor.Kind == AnchorKind.Major)
                majorAnchors.Add(anchor.AnchorSlotId);
        }

        if (majorAnchors.Count == 0)
            return null;

        var dualHead = majorAnchors.Count >= 2 && _rng.NextDouble() < DualHeadChance;

        var finishDefId1 = _finishingPartCandidates[_rng.Next(_finishingPartCandidates.Count)];
        if (!_defs.TryGetPart(finishDefId1, out _))
            return null;

        DefinitionId? finishDefId2 = null;
        if (dualHead)
        {
            finishDefId2 = _finishingPartCandidates[_rng.Next(_finishingPartCandidates.Count)];
            if (!_defs.TryGetPart(finishDefId2.Value, out _))
                dualHead = false;
        }

        var mq = 50 + _rng.Next(51);

        if (dualHead && finishDefId2 is not null)
        {
            if (WeaponItemAssembler.TryBuildDualHead(
                    _defs,
                    ownerId,
                    structDefId,
                    finishDefId1,
                    finishDefId2.Value,
                    materialId.Value,
                    mq,
                    DefaultMonsterAq,
                    out var dualItem))
            {
                return dualItem;
            }
        }

        return WeaponItemAssembler.TryBuildSingleHead(
            _defs,
            ownerId,
            structDefId,
            finishDefId1,
            materialId.Value,
            mq,
            DefaultMonsterAq,
            out var singleItem)
            ? singleItem
            : null;
    }

    /// <summary>
    /// Picks a random material from injected candidates that still resolve in the definition store.
    /// </summary>
    private DefinitionId? PickMaterial()
    {
        var valid = new List<DefinitionId>();
        foreach (var id in _weaponMaterialCandidates)
        {
            if (_defs.TryGetMaterial(id, out _))
                valid.Add(id);
        }

        if (valid.Count == 0)
            return null;

        return valid[_rng.Next(valid.Count)];
    }
}

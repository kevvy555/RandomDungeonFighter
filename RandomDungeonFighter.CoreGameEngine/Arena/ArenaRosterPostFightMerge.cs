using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistance.Dto;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>
/// After an arena match, the in-memory roster character was temporarily replaced with arena
/// loadout equipment. This restores the pre-arena snapshot, then copies combat state from
/// the fight so persistence matches training expectations without saving test gear.
/// </summary>
public static class ArenaRosterPostFightMerge
{
    public static Character RestoreSnapshotThenMergeCombatState(
        CharacterDto preLoadoutSnapshot,
        Character afterFight,
        ItemStorageService itemStorage,
        IDefinitionStore? definitionStore = null)
    {
        ArgumentNullException.ThrowIfNull(preLoadoutSnapshot);
        ArgumentNullException.ThrowIfNull(afterFight);
        ArgumentNullException.ThrowIfNull(itemStorage);

        var restored = preLoadoutSnapshot.ToDomain(definitionStore);
        RebindRestoredItemOwners(restored, itemStorage);
        HydrateOwnedItems(restored, itemStorage);

        // Vitals / combat result (loadout and inventory remain from snapshot)
        restored.Health = afterFight.Health;
        restored.IsDead = afterFight.IsDead;
        restored.DeathState = afterFight.DeathState;
        restored.Blood = afterFight.Blood;
        restored.LifeforceCurrent = System.Math.Min(restored.LifeforceMax, afterFight.LifeforceCurrent);
        if (afterFight.StaminaMax > 0.0)
            restored.StaminaCurrent = (afterFight.StaminaCurrent / afterFight.StaminaMax) * restored.StaminaMax;
        else
            restored.StaminaCurrent = System.Math.Min(restored.StaminaMax, afterFight.StaminaCurrent);

        MergeBodyWoundStateByComponentId(afterFight, restored);
        RemoveOrphanArenaItemsFromStorage(afterFight, restored, itemStorage);
        return restored;
    }

    private static void RemoveOrphanArenaItemsFromStorage(
        Character afterFight,
        Character restored,
        ItemStorageService itemStorage)
    {
        var kept = new HashSet<EntityId>(restored.OwnedItemIds);
        foreach (var id in afterFight.OwnedItemIds)
        {
            if (!kept.Contains(id))
                itemStorage.RemoveItem(id);
        }
    }

    /// <summary>
    /// After roster restore from DTO, arena strip may have cleared <see cref="ItemInstance.OwnerCharacterId"/>
    /// on items that were replaced in-fight. Re-attach ownership for all item references on the character.
    /// </summary>
    private static void RebindRestoredItemOwners(Character character, ItemStorageService itemStorage)
    {
        foreach (var id in character.OwnedItemIds)
            TryAssignItemOwner(itemStorage, id, character.Id);

        foreach (var bp in character.BodyParts)
        {
            foreach (var w in bp.WornItems)
                TryAssignItemOwner(itemStorage, w.ItemId, character.Id);

            if (bp.HeldItemId is { } heldId)
                TryAssignItemOwner(itemStorage, heldId, character.Id);
        }
    }

    private static void TryAssignItemOwner(ItemStorageService itemStorage, EntityId itemId, EntityId characterId)
    {
        if (itemStorage.GetItem(itemId) is ItemInstance item)
            item.OwnerCharacterId = characterId;
    }

    private static void HydrateOwnedItems(Character character, ItemStorageService itemStorage)
    {
        var ownedItems = itemStorage.GetItemsForCharacter(character.Id);
        foreach (var item in ownedItems)
            character.AddOwnedItem(item.ItemId);
    }

    /// <summary>Copies wound/severance state only. Equipment on <paramref name="into"/> (from snapshot) is preserved.</summary>
    private static void MergeBodyWoundStateByComponentId(Character fromFight, Character into)
    {
        var fromById = new Dictionary<Guid, BodyPartComponent>();
        foreach (var p in fromFight.BodyParts)
            fromById[p.ComponentId.Value] = p;

        foreach (var target in into.BodyParts)
        {
            if (!fromById.TryGetValue(target.ComponentId.Value, out var src))
                continue;

            target.ScratchCount = src.ScratchCount;
            target.CutCount = src.CutCount;
            target.DeepWoundCount = src.DeepWoundCount;
            target.BluntCutCount = src.BluntCutCount;
            target.BluntDeepWoundCount = src.BluntDeepWoundCount;
            target.IsSevered = src.IsSevered;
            target.AppliedSeveranceBleedLitresPerSec = src.AppliedSeveranceBleedLitresPerSec;
        }
    }
}

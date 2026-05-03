using RandomDungeonFighter.CoreGameEngine.Commands;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

public sealed partial class DungeonGameScene
{
    // -----------------------------------------------------------------------
    //  Inventory, equipment, drops, and pickups
    // -----------------------------------------------------------------------

    private string ResolvePlayerSpeciesId()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null || string.IsNullOrWhiteSpace(character.SpeciesId))
            return string.Empty;
        return character.SpeciesId;
    }

    private DropActorContext GetPlayerDropContext(string sourceSpeciesId = "player")
    {
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerSeg = _world.Player.Position.Segment;
        var absX = (float)(playerSeg.SegX * segSize + _world.Player.X);
        var absY = (float)(playerSeg.SegY * segSize + _world.Player.Y);
        var playerAbsZ = (long)Math.Round(_sessionController.ZSlice * segSize);
        var depth = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(playerAbsZ) ?? 0;
        return new DropActorContext(absX, absY, depth, 0, sourceSpeciesId);
    }

    private WorldDropService? GetOrCreateDropService()
    {
        if (_worldDropService is not null)
            return _worldDropService;

        if (_monsterService is null)
            return null;

        var resourceSink = _sessionController.CurrentDigState?.ResourceChunks ?? _fallbackDroppedResourceChunks;
        var placedSink = _sessionController.CurrentDigState?.PlacedObjects ?? _fallbackPlacedObjects;
        _worldDropService = new WorldDropService(_monsterService.DroppedItemSink, resourceSink, placedSink);
        _monsterService.WorldDropService = _worldDropService;
        return _worldDropService;
    }

    private IReadOnlyList<ItemInstance> GetWornInventoryItems()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null || character.BodyParts.Count == 0)
            return Array.Empty<ItemInstance>();

        var wornIds = new HashSet<EntityId>();
        foreach (var bodyPart in character.BodyParts)
            foreach (var worn in bodyPart.WornItems)
                wornIds.Add(worn.ItemId);

        if (wornIds.Count == 0)
            return Array.Empty<ItemInstance>();

        var items = _characterService.GetInventoryItems(character);
        var wornItems = new List<ItemInstance>();
        foreach (var item in items)
        {
            if (wornIds.Contains(item.ItemId))
                wornItems.Add(item);
        }

        return wornItems;
    }

    private Task<bool> DropInventoryItemAsync(ItemInstance item)
    {
        var character = _characterService.GetCurrentCharacter();
        var dropService = GetOrCreateDropService();
        if (character is null || dropService is null)
            return Task.FromResult(false);

        if (character.MainHandItemId == item.ItemId)
        {
            _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                new UnequipItemCommand(character.Id, ItemId: item.ItemId));
        }

        foreach (var bodyPart in character.BodyParts)
            bodyPart.RemoveWornItemsByItemId(item.ItemId);

        // Remove from inventory ownership directly; these generated/equipped items are not
        // guaranteed to be inside an item-compartment container.
        character.RemoveOwnedItem(item.ItemId);
        dropService.DropItem(item, GetPlayerDropContext(character.SpeciesId));
        return Task.FromResult(true);
    }

    private Task<bool> DropInventoryMaterialAsync(MaterialSummary summary)
    {
        var character = _characterService.GetCurrentCharacter();
        var dropService = GetOrCreateDropService();
        if (character is null || dropService is null)
            return Task.FromResult(false);

        var chunks = character.GetChunksByMaterial(summary.MaterialId).ToList();
        foreach (var chunk in chunks)
        {
            character.RemoveResourceChunk(chunk.Id);
            dropService.DropResourceChunk(chunk, GetPlayerDropContext("material"));
        }

        return Task.FromResult(chunks.Count > 0);
    }

    private Task<bool> DropInventoryBodyPartAsync(DroppedLimb limb)
    {
        if (_pickupHandler is null)
            return Task.FromResult(false);

        var picked = _pickupHandler.PickedUpLimbs;
        for (var i = 0; i < picked.Count; i++)
        {
            var candidate = picked[i];
            if (!ReferenceEquals(candidate, limb) &&
                (candidate.PartType != limb.PartType || Math.Abs(candidate.Mass - limb.Mass) > 0.0001))
            {
                continue;
            }

            var success = _pickupHandler.DropPickedUpLimb(i, GetPlayerDropContext("player"));
            return Task.FromResult(success);
        }

        return Task.FromResult(false);
    }

    private bool IsInventoryItemEquipped(ItemInstance item)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return false;

        if (character.MainHandItemId == item.ItemId)
            return true;

        foreach (var bodyPart in character.BodyParts)
        {
            foreach (var worn in bodyPart.WornItems)
            {
                if (worn.ItemId == item.ItemId)
                    return true;
            }
        }

        return false;
    }

    private Task<bool> EquipInventoryItemAsync(ItemInstance item)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return Task.FromResult(false);

        var hasCoverageRows = item.ArmourCoverage is { Count: > 0 };
        BodyPartType? boundBodyPartType = null;
        if (_definitionStore is not null &&
            item.Parts.TryGetValue(item.RootPartId, out var rootPartForBinding) &&
            ArmourPartEquipBinding.TryResolveBodyPartType(rootPartForBinding.DefinitionId, out var resolvedType))
        {
            boundBodyPartType = resolvedType;
        }

        // Wearable armour uses body-part slots; anything else uses main-hand hold.
        // Crafted armour may omit IsWearable / ArmourCoverage until first equip — infer from root part def.
        var useBodyPartArmourPath = hasCoverageRows || boundBodyPartType.HasValue;

        if (!useBodyPartArmourPath)
        {
            if (character.MainHandItemId.HasValue)
            {
                _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                    new UnequipItemCommand(character.Id, ItemId: character.MainHandItemId.Value));
            }

            var result = _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                new EquipItemCommand(character.Id, item.ItemId));
            return Task.FromResult(result.Success);
        }

        foreach (var bodyPart in character.BodyParts)
            bodyPart.RemoveWornItemsByItemId(item.ItemId);

        var successCount = 0;
        var materialCategory = ResolveWearMaterialCategory(item);
        var speciesDef = _speciesDefinitionService?.GetDefinition(character.SpeciesId);
        var wearCapabilities = speciesDef?.WearCapabilities;
        var equipService = new EquipService();
        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(equipService);
        var coverageBuilder = _definitionStore is not null ? new ArmourCoverageBuilder(_definitionStore) : null;

        if (hasCoverageRows)
        {
            // Snapshot coverage rows — BuildCoverage mutates item.ArmourCoverage while iterating.
            var coverageRows = item.ArmourCoverage!.ToList();
            foreach (var coverage in coverageRows)
            {
                var target = character.BodyParts.FirstOrDefault(bp => bp.ComponentId == coverage.BodyPartId);
                if (target is null || target.IsSevered)
                    continue;

                var result = equipService.Equip(
                    target,
                    item.ItemId,
                    coverage.ItemPartId,
                    materialCategory,
                    wearCapabilities);
                if (result.Success)
                {
                    if (coverageBuilder is not null)
                        coverageBuilder.BuildCoverage(item, target);
                    successCount++;
                }
            }
        }
        else if (boundBodyPartType.HasValue &&
                 item.Parts.TryGetValue(item.RootPartId, out var rootPart))
        {
            var target = character.BodyParts.FirstOrDefault(bp =>
                bp.PartType == boundBodyPartType.Value &&
                !bp.IsSevered &&
                bp.ParentBodyPartId is null);
            if (target is not null)
            {
                var result = equipService.Equip(
                    target,
                    item.ItemId,
                    rootPart.ComponentId,
                    materialCategory,
                    wearCapabilities);
                if (result.Success)
                {
                    if (coverageBuilder is not null)
                        coverageBuilder.BuildCoverage(item, target);
                    item.IsWearable = true;
                    successCount++;
                }
            }
        }

        return Task.FromResult(successCount > 0);
    }

    private Task<bool> UnequipInventoryItemAsync(ItemInstance item)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return Task.FromResult(false);

        if (character.MainHandItemId == item.ItemId)
        {
            var result = _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                new UnequipItemCommand(character.Id, ItemId: item.ItemId));
            if (result.Success)
                return Task.FromResult(true);
        }

        var removed = false;
        foreach (var bodyPart in character.BodyParts)
        {
            if (bodyPart.RemoveWornItemsByItemId(item.ItemId) > 0)
                removed = true;
        }

        return Task.FromResult(removed);
    }

    private string ResolveWearMaterialCategory(ItemInstance item)
    {
        if (_definitionStore is not null &&
            item.Parts.TryGetValue(item.RootPartId, out var rootPart) &&
            _definitionStore.TryGetMaterial(rootPart.MaterialId, out var matDef))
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

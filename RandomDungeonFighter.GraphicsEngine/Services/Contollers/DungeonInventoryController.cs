using RandomDungeonFighter.CoreGameEngine.Commands;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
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
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.Services.Models;
using RandomDungeonFighter.GraphicsEngine.Services.World;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Owns inventory and equipment operations: drop, equip, unequip, worn-items queries,
/// and drop-service lazy wiring.
/// </summary>
internal sealed class DungeonInventoryController
{
    private readonly CharacterService _characterService;
    private readonly GameSessionController _sessionController;
    private readonly MonsterService? _monsterService;
    private readonly DungeonDropRuntime _drops;
    private readonly Func<ItemPickupHandler?> _getPickupHandler;
    private readonly IDefinitionStore? _definitionStore;
    private readonly DungeonCombatPipeline? _combatPipeline;
    private readonly Func<DungeonWorldDropProvider?> _getWorldDropProvider;

    internal DungeonInventoryController(
        CharacterService characterService,
        GameSessionController sessionController,
        MonsterService? monsterService,
        DungeonDropRuntime drops,
        Func<ItemPickupHandler?> getPickupHandler,
        IDefinitionStore? definitionStore,
        DungeonCombatPipeline? combatPipeline,
        Func<DungeonWorldDropProvider?>? getWorldDropProvider = null)
    {
        _characterService = characterService;
        _sessionController = sessionController;
        _monsterService = monsterService;
        _drops = drops;
        _getPickupHandler = getPickupHandler;
        _definitionStore = definitionStore;
        _combatPipeline = combatPipeline;
        _getWorldDropProvider = getWorldDropProvider ?? (() => null);
    }

    // ── Public API (passed as callbacks to DungeonHudController) ────────

    internal IReadOnlyList<ItemInstance> GetWornInventoryItems()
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

    internal Task<bool> DropInventoryItemAsync(ItemInstance item)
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

        character.RemoveOwnedItem(item.ItemId);
        dropService.DropItem(item, GetPlayerDropContext(character.SpeciesId));
        return Task.FromResult(true);
    }

    internal Task<bool> DropInventoryMaterialAsync(MaterialSummary summary)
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

    internal Task<bool> DropInventoryBodyPartAsync(DroppedLimb limb)
    {
        if (limb.SourceObjectId is not { } sourceId)
            return Task.FromResult(false);

        var dropService = GetOrCreateDropService();
        if (dropService is null)
            return Task.FromResult(false);

        var held = _characterService.GetHeldBodyPartsForCurrentCharacter();
        for (var i = 0; i < held.Count; i++)
        {
            if (held[i].ObjectId != sourceId)
                continue;

            var success = _characterService.TryDropHeldBodyPartAt(i, dropService, GetPlayerDropContext("player"));
            return Task.FromResult(success);
        }

        return Task.FromResult(false);
    }

    internal bool IsInventoryItemEquipped(ItemInstance item)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return false;

        foreach (var bodyPart in character.BodyParts)
        {
            if (bodyPart.PartType == BodyPartType.Hand && bodyPart.HeldItemId == item.ItemId)
                return true;

            foreach (var worn in bodyPart.WornItems)
            {
                if (worn.ItemId == item.ItemId)
                    return true;
            }
        }

        return false;
    }

    internal Task<bool> EquipInventoryItemAsync(ItemInstance item)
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
        var speciesDef = _combatPipeline?.SpeciesDefinitionService?.GetDefinition(character.SpeciesId);
        var wearCapabilities = speciesDef?.WearCapabilities;
        var equipService = new EquipService();
        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(equipService);
        var coverageBuilder = _definitionStore is not null ? new ArmourCoverageBuilder(_definitionStore) : null;

        if (hasCoverageRows)
        {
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

    internal Task<bool> UnequipInventoryItemAsync(ItemInstance item)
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

    // ── Private helpers ──────────────────────────────────────────────────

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
        var playerSeg = _sessionController.World.Player.Position.Segment;
        var absX = (float)(playerSeg.SegX * segSize + _sessionController.World.Player.X);
        var absY = (float)(playerSeg.SegY * segSize + _sessionController.World.Player.Y);
        var playerAbsZ = (long)Math.Round(_sessionController.ZSlice * segSize);
        var depth = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(playerAbsZ) ?? 0;
        var location = _getWorldDropProvider()?.ResolveDropLocationContext()
            ?? (_sessionController.IsSurfaceMode ? PlacedLocationContext.Surface : PlacedLocationContext.Dungeon);
        var dungeonIndex = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelInfo(playerAbsZ)?.DungeonIndex ?? 0;
        return new DropActorContext(absX, absY, depth, dungeonIndex, sourceSpeciesId, location, playerAbsZ);
    }

    private WorldDropService? GetOrCreateDropService() =>
        _getWorldDropProvider()?.GetOrCreate() ?? _drops.WorldDropService;

    private string ResolveWearMaterialCategory(ItemInstance item)
    {
        if (_definitionStore is not null &&
            item.Parts.TryGetValue(item.RootPartId, out var rootPart) &&
            _definitionStore.TryGetMaterial(rootPart.MaterialId, out var matDef))
        {
            return MapWearCategoryGroup(matDef.CategoryGroup);
        }

        return "Metal";
    }

    internal static string MapWearCategoryGroup(MaterialCategoryGroup group) =>
        group switch
        {
            MaterialCategoryGroup.LightLayer => "Cloth",
            MaterialCategoryGroup.MediumLayer => "Leather",
            MaterialCategoryGroup.HeavyLayer => "Metal",
            _ => "Metal"
        };
}

using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Services.World;

/// <summary>
/// Core authority for floor item acquisition: wear armour when possible, else bag, else hold weapon, else no space.
/// </summary>
public sealed class WorldItemPickupService
{
    private readonly CharacterService _characterService;
    private readonly IDefinitionStore? _definitionStore;
    private readonly Func<string, SpeciesDefinition?>? _resolveSpecies;
    private readonly EquipService _equipService;

    public WorldItemPickupService(
        CharacterService characterService,
        IDefinitionStore? definitionStore = null,
        Func<string, SpeciesDefinition?>? resolveSpecies = null)
    {
        _characterService = characterService ?? throw new ArgumentNullException(nameof(characterService));
        _definitionStore = definitionStore;
        _resolveSpecies = resolveSpecies;
        _equipService = new EquipService();
        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(_equipService);
    }

    /// <summary>
    /// Wearable armour first, then container storage, then main hand for weapons/tools, else no space.
    /// </summary>
    public PickupResult TryAcquireItem(Character character, ItemInstance item)
    {
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(item);

        item.OwnerCharacterId = character.Id;
        _characterService.ItemStorage.StoreItem(item);

        if (_definitionStore is not null
            && ContainerWearSlots.TryGetWearSlots(item, _definitionStore, out var containerSlots))
        {
            item.IsWearable = true;
            if (TryWearContainer(character, item, containerSlots, out var wearMsg))
            {
                character.AddOwnedItem(item.ItemId);
                return PickupResult.Succeeded(ResolveDisplayName(item));
            }

            return PickupResult.WearFailed(wearMsg ?? "No availible body part to wear item on.");
        }

        if (item.IsWearable && TryAutoWear(character, item))
        {
            character.AddOwnedItem(item.ItemId);
            return PickupResult.Succeeded(ResolveDisplayName(item));
        }

        if (_characterService.StoreItemForCurrentCharacter(item))
            return PickupResult.Succeeded(ResolveDisplayName(item));

        if (!item.IsWearable && character.MainHandItemId is null && character.TryHoldItem(item.ItemId))
        {
            character.AddOwnedItem(item.ItemId);
            return PickupResult.Succeeded(ResolveDisplayName(item));
        }

        return PickupResult.NoSpace;
    }

    private bool TryWearContainer(
        Character character,
        ItemInstance item,
        IReadOnlyList<BodyPartType> slots,
        out string? failureMessage)
    {
        failureMessage = "No availible body part to wear item on.";
        var capabilities = ResolveWearCapabilities(character.SpeciesId);
        if (capabilities is null || !item.Parts.TryGetValue(item.RootPartId, out var rootPart))
            return false;

        var materialCategory = ResolveWearMaterialCategory(rootPart.MaterialId);
        return character.TryWearItemOnFirstAvailableBodyPart(
            item,
            slots,
            _equipService,
            capabilities,
            materialCategory,
            out failureMessage);
    }

    private bool TryAutoWear(Character character, ItemInstance item)
    {
        if (_definitionStore is null || _resolveSpecies is null)
            return false;

        var capabilities = ResolveWearCapabilities(character.SpeciesId);
        if (capabilities is null)
            return false;

        if (!item.Parts.TryGetValue(item.RootPartId, out var rootPart))
            return false;

        var materialCategory = ResolveWearMaterialCategory(rootPart.MaterialId);
        var wornPartId = item.RootPartId;

        if (!TryResolveArmourTargetBodyPart(rootPart.DefinitionId, out var targetBodyPart))
            return false;

        foreach (var bodyPart in character.BodyParts)
        {
            if (bodyPart.PartType != targetBodyPart || bodyPart.IsSevered)
                continue;

            var result = _equipService.Equip(
                bodyPart,
                item.ItemId,
                wornPartId,
                materialCategory,
                capabilities);

            if (result.Success)
                return true;
        }

        return false;
    }

    private bool TryResolveArmourTargetBodyPart(DefinitionId armourPartDefinitionId, out BodyPartType targetBodyPart)
    {
        if (ArmourPartEquipBinding.TryResolveBodyPartType(armourPartDefinitionId, out targetBodyPart))
            return true;

        if (_definitionStore is not null
            && _definitionStore.TryGetPart(armourPartDefinitionId, out var partDef)
            && partDef.WearableOnBodyParts is { Count: > 0 } wearable)
        {
            targetBodyPart = wearable[0];
            return true;
        }

        targetBodyPart = default;
        return false;
    }

    private string ResolveWearMaterialCategory(DefinitionId materialId)
    {
        if (_definitionStore is not null &&
            _definitionStore.TryGetMaterial(materialId, out var matDef))
        {
            return matDef.CategoryGroup switch
            {
                MaterialCategoryGroup.LightLayer => "Cloth",
                MaterialCategoryGroup.MediumLayer => "Leather",
                MaterialCategoryGroup.HeavyLayer => "Metal",
                _ => "Cloth"
            };
        }

        return "Cloth";
    }

    private IReadOnlyDictionary<BodyPartType, BodyPartWearCapability>? ResolveWearCapabilities(string speciesId)
    {
        if (_resolveSpecies is null || string.IsNullOrWhiteSpace(speciesId))
            return null;

        var species = _resolveSpecies(speciesId);
        return species?.WearCapabilities;
    }

    /// <summary>
    /// Builds a finalized salvage <see cref="ItemInstance"/> for a detached weapon part.
    /// </summary>
    public static ItemInstance CreateSalvageItem(ItemPartComponent part, IDefinitionStore definitions)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(definitions);

        var partId = part.PartId;
        var itemId = EntityId.New();
        var salvageItem = new ItemInstance(new SchemaVersion(1), definitions.DefinitionVersion, itemId, partId);
        salvageItem.Parts[partId] = part;
        salvageItem.Name = "Salvaged Part";
        salvageItem.LifecycleState = ItemLifecycleState.Finalized;
        return salvageItem;
    }

    /// <summary>
    /// Creates a salvage <see cref="ItemInstance"/> from a detached part and acquires it when a character exists.
    /// </summary>
    public PickupResult TryPickupSalvagePart(Character? character, ItemPartComponent part, IDefinitionStore definitions)
    {
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(definitions);

        if (character is null)
            return PickupResult.SalvageWithoutCharacter();

        var salvageItem = CreateSalvageItem(part, definitions);
        salvageItem.OwnerCharacterId = character.Id;

        var acquire = TryAcquireItem(character, salvageItem);
        if (acquire.Success)
            return PickupResult.SucceededWithMessage("Picked up part!");

        return acquire;
    }

    /// <summary>
    /// Acquires a dropped weapon or key item for the current character.
    /// </summary>
    public PickupResult TryPickupDroppedWeapon(Character? character, ItemInstance? item, string? sourceSpeciesId)
    {
        if (item is null)
            return PickupResult.SucceededWithMessage("Picked up weapon!");

        if (character is null)
        {
            return PickupResult.SucceededWithMessage(
                sourceSpeciesId == "key" || item.Tags.Contains("key")
                    ? "Picked up key"
                    : $"Picked up {ResolveDisplayName(item)}!");
        }

        var result = TryAcquireItem(character, item);
        if (!result.Success)
            return result;

        if (sourceSpeciesId == "key" || item.Tags.Contains("key"))
            return PickupResult.SucceededWithMessage("Picked up key");

        return PickupResult.SucceededWithMessage($"Picked up {ResolveDisplayName(item)}!");
    }

    /// <summary>
    /// Acquires a corpse key item and returns a loot-specific success message.
    /// </summary>
    public PickupResult TryLootCorpseKey(Character character, ItemInstance item)
    {
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(item);

        var result = TryAcquireItem(character, item);
        if (!result.Success)
            return result;

        var label = item.Tags.Contains("key") || item.Tags.Contains("Key")
            ? "Found Key"
            : $"Looted {ResolveDisplayName(item)}";
        return PickupResult.SucceededWithMessage(label);
    }

    /// <summary>
    /// Acquires an item linked to a floor <see cref="PlacedObject"/>.
    /// </summary>
    public PickupResult TryPickupPlacedItem(Character? character, ItemInstance? item, string displayName)
    {
        if (item is null)
            return PickupResult.InvalidItem;

        if (character is null)
            return PickupResult.NoSpace;

        var result = TryAcquireItem(character, item);
        if (!result.Success)
            return result;

        var name = !string.IsNullOrWhiteSpace(item.Name) ? item.Name : displayName;
        var label = string.IsNullOrWhiteSpace(name) ? "item" : name;
        return PickupResult.Succeeded(label);
    }

    /// <summary>
    /// Adds a severed body part to the character's held-body-part list.
    /// </summary>
    public PickupResult TryPickupHeldBodyPart(Character character, HeldBodyPart part)
    {
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(part);

        character.AddHeldBodyPart(part);
        return PickupResult.SucceededWithMessage($"Picked up severed {part.PartType}!");
    }

    /// <summary>
    /// Builds a <see cref="HeldBodyPart"/> from a floor <see cref="PlacedObject"/> body-part entry.
    /// </summary>
    public static HeldBodyPart FromPlacedBodyPart(PlacedObject obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        var partType = Enum.TryParse<BodyPartType>(obj.PartType, out var parsed)
            ? parsed
            : BodyPartType.Head;

        return new HeldBodyPart
        {
            ObjectId = EntityId.New(),
            DisplayName = string.IsNullOrWhiteSpace(obj.DisplayName) ? $"Severed {partType}" : obj.DisplayName,
            SpeciesId = obj.SpeciesId.Value,
            PrimaryMaterialId = obj.MaterialId,
            PartType = partType,
            PickupMassKg = obj.Mass,
            Width = 0.1,
            Height = 0.15,
            Depth = 0.05
        };
    }

    private static string ResolveDisplayName(ItemInstance item) =>
        string.IsNullOrWhiteSpace(item.Name) ? "item" : item.Name;
}

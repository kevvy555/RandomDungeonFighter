using System;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Services.World;

/// <summary>
/// Core authority for DD-12 item acquisition: container first, then hand, then no space.
/// </summary>
public sealed class WorldItemPickupService
{
    private readonly CharacterService _characterService;

    public WorldItemPickupService(CharacterService characterService)
    {
        _characterService = characterService ?? throw new ArgumentNullException(nameof(characterService));
    }

    /// <summary>
    /// DD-12: store in container, else hold in hand, else fail with no space.
    /// </summary>
    public PickupResult TryAcquireItem(Character character, ItemInstance item)
    {
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(item);

        item.OwnerCharacterId = character.Id;

        var stored = _characterService.StoreItemForCurrentCharacter(item);
        if (stored)
            return PickupResult.Succeeded(ResolveDisplayName(item));

        if (character.TryHoldItem(item.ItemId))
        {
            character.AddOwnedItem(item.ItemId);
            _characterService.ItemStorage.StoreItem(item);
            return PickupResult.Succeeded(ResolveDisplayName(item));
        }

        return PickupResult.NoSpace;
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

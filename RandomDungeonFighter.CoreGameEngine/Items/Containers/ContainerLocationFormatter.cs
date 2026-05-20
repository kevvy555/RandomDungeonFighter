using System;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;

namespace RandomDungeonFighter.CoreGameEngine.Items.Containers;

/// <summary>
/// Resolves which worn/held container holds an inventory item for UI labels.
/// </summary>
public static class ContainerLocationFormatter
{
    /// <summary>
    /// Returns the display name of the container item holding <paramref name="itemId"/>, or null.
    /// </summary>
    public static string? FormatContainerLocation(
        Character? character,
        EntityId itemId,
        ItemStorageService itemStorage,
        IDefinitionStore? definitionStore)
    {
        if (character is null)
            return null;

        foreach (var bodyPart in character.BodyParts)
        {
            if (bodyPart.HeldItemId is { } heldId
                && TryResolveContainerName(heldId, itemId, itemStorage, definitionStore, out var heldName))
                return heldName;

            foreach (var worn in bodyPart.WornItems)
            {
                if (TryResolveContainerName(worn.ItemId, itemId, itemStorage, definitionStore, out var wornName))
                    return wornName;
            }
        }

        return null;
    }

    private static bool TryResolveContainerName(
        EntityId containerItemId,
        EntityId targetItemId,
        ItemStorageService itemStorage,
        IDefinitionStore? definitionStore,
        out string? containerName)
    {
        containerName = null;
        var container = itemStorage.GetItem(containerItemId);
        if (container is null)
            return false;

        foreach (var part in container.Parts.Values)
        {
            if (part.Compartment is null)
                continue;

            if (!part.Compartment.Contents.Contains(targetItemId))
                continue;

            containerName = ResolveItemDisplayName(container, definitionStore);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Sums compartment capacity for a container item (litres).
    /// </summary>
    public static (double UsedLitres, double MaxLitres) GetContainerCapacity(
        ItemInstance containerItem,
        ItemStorageService itemStorage)
    {
        double used = 0;
        double max = 0;
        foreach (var part in containerItem.Parts.Values)
        {
            if (part.Compartment is null)
                continue;

            max += part.Compartment.MaxVolume;
            used += part.Compartment.CurrentVolume;
        }

        return (used, max);
    }

    private static string ResolveItemDisplayName(ItemInstance item, IDefinitionStore? definitionStore)
    {
        if (!string.IsNullOrWhiteSpace(item.Name))
            return item.Name;

        if (definitionStore is not null
            && item.Parts.TryGetValue(item.RootPartId, out var rootPart)
            && definitionStore.TryGetPart(rootPart.DefinitionId, out var partDef))
            return partDef.DisplayName;

        return "Container";
    }
}

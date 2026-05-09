using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Items.Containers;

/// <summary>
/// Handles the destruction of a container item: marks it destroyed, ejects all
/// compartment contents as <see cref="PlacedObject"/> entries, and creates a
/// scrap remnant (same material, weight halved).
/// Cascades into nested containers.
/// </summary>
public sealed class ContainerDestructionService
{
    /// <summary>
    /// Destroys <paramref name="container"/> and produces world-placed ejected objects
    /// and a scrap remnant for the destroyed container itself.
    /// </summary>
    /// <param name="container">The item instance being destroyed.</param>
    /// <param name="locationContext">Where the ejection occurs.</param>
    /// <param name="dungeonIndex">Dungeon index of the destruction site.</param>
    /// <param name="depthLevel">Depth layer at the destruction site.</param>
    /// <param name="gameSecondsNow">Current game-time in seconds (used to timestamp scrap).</param>
    /// <param name="resolveItem">
    /// Callback to resolve a nested <see cref="ItemInstance"/> by its entity ID string.
    /// Used for cascade destruction of nested containers.
    /// </param>
    /// <returns>
    /// Collection of <see cref="PlacedObject"/> entries to be added to the world
    /// (ejected contents + scrap remnant).
    /// </returns>
    public IReadOnlyList<PlacedObject> Destroy(
        ItemInstance container,
        PlacedLocationContext locationContext,
        int dungeonIndex,
        int depthLevel,
        double gameSecondsNow,
        Func<string, ItemInstance?>? resolveItem = null)
    {
        if (container is null)
            throw new ArgumentNullException(nameof(container));

        container.PhysicalLifecycleState = LifecycleState.Destroyed;

        var ejected = new List<PlacedObject>();

        EjectCompartments(container, locationContext, dungeonIndex, depthLevel, gameSecondsNow, resolveItem, ejected);

        ejected.Add(CreateScrap(container, locationContext, dungeonIndex, depthLevel, gameSecondsNow));

        return ejected;
    }

    private void EjectCompartments(
        ItemInstance container,
        PlacedLocationContext locationContext,
        int dungeonIndex,
        int depthLevel,
        double gameSecondsNow,
        Func<string, ItemInstance?>? resolveItem,
        List<PlacedObject> results)
    {
        foreach (var (_, part) in container.Parts)
        {
            if (part.Compartment is null)
                continue;

            foreach (var contentId in part.Compartment.Contents)
            {
                var nestedItem = resolveItem?.Invoke(contentId.Value.ToString());

                if (nestedItem is not null && nestedItem.IsPlaceable)
                {
                    // Cascade into nested containers
                    if (nestedItem.Parts.Count > 0)
                    {
                        bool hasCompartment = false;
                        foreach (var (_, nestedPart) in nestedItem.Parts)
                        {
                            if (nestedPart.Compartment is not null)
                            {
                                hasCompartment = true;
                                break;
                            }
                        }

                        if (hasCompartment)
                        {
                            EjectCompartments(nestedItem, locationContext, dungeonIndex, depthLevel, gameSecondsNow, resolveItem, results);
                            nestedItem.PhysicalLifecycleState = LifecycleState.Destroyed;
                            results.Add(CreateScrap(nestedItem, locationContext, dungeonIndex, depthLevel, gameSecondsNow));
                            continue;
                        }
                    }

                    results.Add(new PlacedObject
                    {
                        ObjectId = Guid.NewGuid(),
                        Category = PlacedObjectCategory.Item,
                        Location = locationContext,
                        DepthLevel = depthLevel,
                        DungeonIndex = dungeonIndex,
                        DisplayName = nestedItem.Name,
                        IsActive = true,
                        IsScrap = false,
                        GameSecondsCreated = gameSecondsNow,
                        PhysicalLifecycleState = nestedItem.PhysicalLifecycleState,
                        LinkedItemId = nestedItem.ItemId
                    });
                }
                else
                {
                    // Content cannot be resolved to an item — emit minimal debris
                    results.Add(new PlacedObject
                    {
                        ObjectId = Guid.NewGuid(),
                        Category = PlacedObjectCategory.Debris,
                        Location = locationContext,
                        DepthLevel = depthLevel,
                        DungeonIndex = dungeonIndex,
                        DisplayName = "Debris",
                        IsActive = true,
                        IsScrap = true,
                        GameSecondsCreated = gameSecondsNow,
                        PhysicalLifecycleState = LifecycleState.Destroyed
                    });
                }
            }
        }
    }

    private static PlacedObject CreateScrap(
        ItemInstance source,
        PlacedLocationContext locationContext,
        int dungeonIndex,
        int depthLevel,
        double gameSecondsNow)
    {
        double originalMass = 0.0;
        DefinitionId materialId = default;
        bool hasMaterial = false;

        foreach (var (_, part) in source.Parts)
        {
            originalMass += part.Mass;
            if (!hasMaterial)
            {
                materialId = part.MaterialId;
                hasMaterial = true;
            }
        }

        return new PlacedObject
        {
            ObjectId = Guid.NewGuid(),
            Category = PlacedObjectCategory.Debris,
            Location = locationContext,
            DepthLevel = depthLevel,
            DungeonIndex = dungeonIndex,
            Mass = (float)(originalMass * 0.5),
            DisplayName = "Scrap",
            IsActive = true,
            IsScrap = true,
            GameSecondsCreated = gameSecondsNow,
            PhysicalLifecycleState = LifecycleState.Destroyed,
            MaterialId = materialId,
            LinkedItemId = source.ItemId
        };
    }
}

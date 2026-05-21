using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

/// <summary>
/// Builds inspect sections for floor pickup targets (Shift+right-click).
/// </summary>
internal static class FloorInspectFormatter
{
    internal static bool TryBuildSections(
        PickupClickTarget target,
        GameSessionController session,
        MonsterService? monsters,
        CharacterService characters,
        IDefinitionStore? store,
        out IReadOnlyList<PartInspectSection> sections,
        out string title) =>
        TryBuildSections(target, session.CurrentDigState, monsters, characters, store, out sections, out title);

    internal static bool TryBuildSections(
        PickupClickTarget target,
        CelestialBodyState? digState,
        MonsterService? monsters,
        CharacterService characters,
        IDefinitionStore? store,
        out IReadOnlyList<PartInspectSection> sections,
        out string title)
    {
        sections = Array.Empty<PartInspectSection>();
        title = "INSPECT";

        return target.Kind switch
        {
            PickupClickTargetKind.PlacedItem => TryBuildPlacedItem(target, digState, characters, store, out sections, out title),
            PickupClickTargetKind.PlacedBodyPart => TryBuildPlacedBodyPart(target, digState, store, out sections, out title),
            PickupClickTargetKind.ResourceChunk => TryBuildResourceChunk(target, digState, store, out sections, out title),
            PickupClickTargetKind.Corpse => TryBuildCorpse(target, monsters, characters, store, out sections, out title),
            _ => false
        };
    }

    private static bool TryBuildPlacedItem(
        PickupClickTarget target,
        CelestialBodyState? digState,
        CharacterService characters,
        IDefinitionStore? store,
        out IReadOnlyList<PartInspectSection> sections,
        out string title)
    {
        sections = Array.Empty<PartInspectSection>();
        title = "INSPECT ITEM PARTS";

        if (!TryGetPlacedObject(target, digState, out var obj))
            return false;

        var item = characters.ItemStorage.GetItem(obj.LinkedItemId);
        if (item is null)
            return false;

        sections = InventoryPartInspectFormatter.BuildSections(item, store);
        return true;
    }

    private static bool TryBuildPlacedBodyPart(
        PickupClickTarget target,
        CelestialBodyState? digState,
        IDefinitionStore? store,
        out IReadOnlyList<PartInspectSection> sections,
        out string title)
    {
        sections = Array.Empty<PartInspectSection>();
        title = "INSPECT BODY PART";

        if (!TryGetPlacedObject(target, digState, out var obj))
            return false;

        if (!obj.Category.HasFlag(PlacedObjectCategory.BodyPart))
            return false;

        var partType = Enum.TryParse<BodyPartType>(obj.PartType, out var parsed)
            ? parsed
            : BodyPartType.Head;

        var materialName = ResolveMaterialDisplayName(store, obj.MaterialId);
        var speciesText = string.IsNullOrWhiteSpace(obj.SpeciesId.Value) ? "N/A" : obj.SpeciesId.Value;
        var displayName = string.IsNullOrWhiteSpace(obj.DisplayName) ? $"Severed {partType}" : obj.DisplayName;

        var lines = new List<PartInspectLine>
        {
            new("Display name", displayName),
            new("Part type", partType.ToString()),
            new("Species", speciesText),
            new("Material", materialName),
            new("Mass", PhysicalQuantityFormatter.FormatMassKg(obj.Mass)),
            new("Lifecycle", obj.PhysicalLifecycleState.ToString()),
            new("Scrap", obj.IsScrap ? "Yes" : "No")
        };

        sections = new[] { new PartInspectSection(displayName, lines) };
        return true;
    }

    private static bool TryBuildResourceChunk(
        PickupClickTarget target,
        CelestialBodyState? digState,
        IDefinitionStore? store,
        out IReadOnlyList<PartInspectSection> sections,
        out string title)
    {
        sections = Array.Empty<PartInspectSection>();
        title = "INSPECT RESOURCE";

        if (digState is null || target.ListIndex < 0 || target.ListIndex >= digState.ResourceChunks.Count)
            return false;

        var chunk = digState.ResourceChunks[target.ListIndex];
        if (!chunk.IsActive)
            return false;

        var label = string.IsNullOrWhiteSpace(chunk.Name) ? "Resource" : chunk.Name;
        var materialName = ResolveMaterialDisplayName(store, chunk.MaterialId);

        var physicalLines = new List<PartInspectLine>
        {
            new("Name", label),
            new("Material", materialName),
            new("Volume", PhysicalQuantityFormatter.FormatVolumeM3(chunk.Volume)),
            new("Mass", PhysicalQuantityFormatter.FormatMassKg(chunk.Mass)),
            new("Dimensions (m)", $"{chunk.Width:F3} x {chunk.Height:F3} x {chunk.Depth:F3}"),
            new("Purity", $"{chunk.Purity:P0}"),
            new("Yield", $"{chunk.Yield:P0}")
        };

        var sectionsList = new List<PartInspectSection>
        {
            new PartInspectSection(label, physicalLines)
        };

        if (store != null && store.TryGetMaterial(chunk.MaterialId, out var matDef))
        {
            var matLines = new List<PartInspectLine>
            {
                new("Durability", $"{matDef.BaseProps.Durability:F1}"),
                new("Density", $"{matDef.BaseProps.Density:F1}"),
                new("Structural strength", $"{matDef.BaseProps.StructuralStrength:F1}"),
                new("Flexibility", $"{matDef.BaseProps.Flexibility:F1}"),
                new("Magical affinity", $"{matDef.BaseProps.MagicalAffinity:F2}"),
                new("Magical conductivity", $"{matDef.BaseProps.MagicalConductivity:F2}"),
                new("Stability", $"{matDef.BaseProps.Stability:F1}"),
                new("Inherent essence", $"{matDef.BaseProps.InherentEssence:F1}")
            };
            sectionsList.Add(new PartInspectSection("Material properties", matLines));
        }

        sections = sectionsList;
        return true;
    }

    private static bool TryBuildCorpse(
        PickupClickTarget target,
        MonsterService? monsters,
        CharacterService characters,
        IDefinitionStore? store,
        out IReadOnlyList<PartInspectSection> sections,
        out string title)
    {
        sections = Array.Empty<PartInspectSection>();
        title = "INSPECT CORPSE LOOT";

        if (monsters is null || target.ListIndex < 0 || target.ListIndex >= monsters.DeadMonsters.Count)
            return false;

        var corpse = monsters.DeadMonsters[target.ListIndex];
        if (!corpse.IsActive)
            return false;

        if (!PickupClickResolver.CorpseHasPickupEntries(corpse))
            return false;

        var sectionsList = new List<PartInspectSection>();
        var corpseName = string.IsNullOrWhiteSpace(corpse.Name)
            ? (string.IsNullOrWhiteSpace(corpse.SpeciesId) ? "Corpse" : corpse.SpeciesId)
            : corpse.Name;

        sectionsList.Add(new PartInspectSection(
            corpseName,
            new[]
            {
                new PartInspectLine("Species", string.IsNullOrWhiteSpace(corpse.SpeciesId) ? "N/A" : corpse.SpeciesId),
                new PartInspectLine("Depth level", $"{corpse.DepthLevel}")
            }));

        if (corpse.CarriedKeyId is { } keyId)
        {
            var keyItem = characters.ItemStorage.GetItem(keyId);
            if (keyItem is not null)
            {
                var keySections = InventoryPartInspectFormatter.BuildSections(keyItem, store);
                foreach (var s in keySections)
                    sectionsList.Add(new PartInspectSection($"Key - {s.Heading}", s.Lines));
            }
            else
            {
                sectionsList.Add(new PartInspectSection(
                    "Key",
                    new[] { new PartInspectLine("Item id", keyId.Value.ToString()) }));
            }
        }

        foreach (var bodyPart in corpse.BodyParts)
        {
            foreach (var worn in bodyPart.WornItems)
            {
                var wornItem = characters.ItemStorage.GetItem(worn.ItemId);
                if (wornItem is null)
                    continue;

                var wornSections = InventoryPartInspectFormatter.BuildSections(wornItem, store);
                foreach (var s in wornSections)
                    sectionsList.Add(new PartInspectSection($"Worn - {s.Heading}", s.Lines));
            }
        }

        var chunkIndex = 0;
        foreach (var chunk in corpse.ResourceChunks.Values)
        {
            chunkIndex++;
            var chunkLabel = string.IsNullOrWhiteSpace(chunk.Name) ? $"Loot {chunkIndex}" : chunk.Name;
            var matName = ResolveMaterialDisplayName(store, chunk.MaterialId);
            sectionsList.Add(new PartInspectSection(
                chunkLabel,
                new[]
                {
                    new PartInspectLine("Material", matName),
                    new PartInspectLine("Volume", PhysicalQuantityFormatter.FormatVolumeM3(chunk.Volume)),
                    new PartInspectLine("Mass", PhysicalQuantityFormatter.FormatMassKg(chunk.Mass)),
                    new PartInspectLine("Purity", $"{chunk.Purity:P0}")
                }));
        }

        sections = sectionsList;
        return true;
    }

    private static bool TryGetPlacedObject(
        PickupClickTarget target,
        CelestialBodyState? digState,
        out PlacedObject obj)
    {
        obj = null!;
        if (digState is null || target.ListIndex < 0 || target.ListIndex >= digState.PlacedObjects.Count)
            return false;

        obj = digState.PlacedObjects[target.ListIndex];
        return obj.IsActive;
    }

    private static string ResolveMaterialDisplayName(IDefinitionStore? store, DefinitionId materialId)
    {
        if (store == null)
            return "N/A";

        if (store.TryGetMaterial(materialId, out var mat) && !string.IsNullOrWhiteSpace(mat.DisplayName))
            return mat.DisplayName;

        return string.IsNullOrWhiteSpace(materialId.Value) ? "N/A" : materialId.Value;
    }
}

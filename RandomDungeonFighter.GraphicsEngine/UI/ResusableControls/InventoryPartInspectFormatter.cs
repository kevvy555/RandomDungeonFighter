using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

/// <summary>Layout constants for the item inspect overlay.</summary>
internal static class InventoryInspectLayout
{
    internal const float CloseButtonMinWidth = 100f;
    internal const float CloseButtonMinHeight = 150f;
}

internal sealed record PartInspectLine(string Label, string Value);

internal sealed record PartInspectSection(string Heading, IReadOnlyList<PartInspectLine> Lines);

/// <summary>
/// Builds structured inspect text for an <see cref="ItemInstance"/> from definitions and part instances.
/// </summary>
internal static class InventoryPartInspectFormatter
{
    internal static IReadOnlyList<PartInspectSection> BuildSections(ItemInstance item, IDefinitionStore? store)
    {
        if (item.Parts.Count == 0)
        {
            return new[]
            {
                new PartInspectSection(
                    "Item",
                    new[] { new PartInspectLine("Parts", "None") })
            };
        }

        var sections = new List<PartInspectSection>();
        foreach (var kvp in item.Parts.OrderBy(p => p.Key.Value.ToString(), StringComparer.Ordinal))
        {
            var part = kvp.Value;
            sections.Add(BuildPartSection(part, store));
        }

        return sections;
    }

    private static PartInspectSection BuildPartSection(ItemPartComponent part, IDefinitionStore? store)
    {
        string partName;
        string categoryText;
        string effectsText;

        if (store != null && store.TryGetPart(part.DefinitionId, out var partDef))
        {
            partName = string.IsNullOrWhiteSpace(partDef.DisplayName) ? part.DefinitionId.Value : partDef.DisplayName;
            categoryText = partDef.Category.ToString();
            effectsText = FormatEffects(partDef, store);
        }
        else
        {
            partName = string.IsNullOrWhiteSpace(part.DefinitionId.Value) ? "N/A" : part.DefinitionId.Value;
            categoryText = "N/A";
            effectsText = store == null ? "N/A" : "None";
        }

        var materialName = ResolveMaterialDisplayName(store, part.MaterialId);

        var lines = new List<PartInspectLine>
        {
            new("Material", materialName),
            new("AQ", $"{part.AQ}"),
            new("MQ", $"{part.MQ}"),
            new("Durability", $"{part.Durability.Current01:P0}"),
            new("Mass", PhysicalQuantityFormatter.FormatMassKg(part.Mass)),
            new("Dimensions (m)", $"{part.Width:F3} x {part.Height:F3} x {part.Depth:F3}"),
            new("Part category", categoryText),
            new("Effects", effectsText),
            new("Instability", $"{part.Instability.Current}")
        };

        return new PartInspectSection(partName, lines);
    }

    private static string ResolveMaterialDisplayName(IDefinitionStore? store, DefinitionId materialId)
    {
        if (store == null)
            return "N/A";

        if (store.TryGetMaterial(materialId, out var mat) && !string.IsNullOrWhiteSpace(mat.DisplayName))
            return mat.DisplayName;

        return string.IsNullOrWhiteSpace(materialId.Value) ? "N/A" : materialId.Value;
    }

    private static string FormatEffects(PartDef partDef, IDefinitionStore store)
    {
        if (partDef.Effects == null || partDef.Effects.Count == 0)
            return "None";

        var parts = new List<string>();
        foreach (var binding in partDef.Effects)
        {
            if (store.TryGetEffect(binding.EffectDefId, out var effect) &&
                !string.IsNullOrWhiteSpace(effect.DisplayName))
                parts.Add(effect.DisplayName);
            else
                parts.Add(binding.EffectDefId.Value);
        }

        return parts.Count == 0 ? "None" : string.Join(", ", parts);
    }
}

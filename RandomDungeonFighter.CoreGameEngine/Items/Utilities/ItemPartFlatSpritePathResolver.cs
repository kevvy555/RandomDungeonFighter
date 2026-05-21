using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Utilities;

/// <summary>
/// Resolves content asset paths for flat UI (compact combat armour cells, crafting canvas, item previews).
/// Structural parts use <see cref="MaterialDef.StructuralSwatchSprites"/> from <see cref="IDefinitionStore"/>; finishing
/// parts may use <see cref="PartDef.VisualVariants"/> (deterministic pick) then <see cref="PartDef.DefaultSprite"/>.
/// </summary>
public static class ItemPartFlatSpritePathResolver
{
    /// <summary>
    /// Full asset path for a structural swatch from material id, or null when the material has no swatches or <paramref name="defs"/> is null.
    /// When multiple swatches exist, one is chosen deterministically from <paramref name="partInstanceId"/>.
    /// </summary>
    public static string? ResolveStructuralMaterialSpriteAssetPath(
        string materialId,
        Guid partInstanceId,
        IDefinitionStore? defs)
    {
        if (defs is null || string.IsNullOrEmpty(materialId))
            return null;

        if (!defs.TryGetMaterial(new DefinitionId(materialId), out var mat))
            return null;

        var sprites = mat.StructuralSwatchSprites;
        if (sprites is null || sprites.Count == 0)
            return null;

        var idx = (int)((uint)partInstanceId.GetHashCode()
                        ^ (uint)StringComparer.OrdinalIgnoreCase.GetHashCode(materialId))
                  % sprites.Count;
        if (idx < 0)
            idx += sprites.Count;

        var path = sprites[idx].AssetPath;
        return string.IsNullOrEmpty(path) ? null : path;
    }

    /// <summary>
    /// Sprite path for flat HUD-style rendering: structural from material swatches (fallback
    /// <see cref="PartDef.DefaultSprite"/>), finishing and augment from part default sprite only.
    /// </summary>
    public static string? ResolveSpriteAssetPath(
        PartDef partDef,
        ItemPartComponent part,
        IDefinitionStore? defs,
        IReadOnlyList<string>? itemTags = null)
    {
        ArgumentNullException.ThrowIfNull(partDef);
        ArgumentNullException.ThrowIfNull(part);

        if (partDef.Id.Value.Equals("key", StringComparison.OrdinalIgnoreCase))
        {
            var keyPath = ResolveDungeonKeySpritePath(itemTags);
            if (!string.IsNullOrEmpty(keyPath))
                return keyPath;
        }

        if (partDef.Category == PartCategory.Structural)
        {
            var matPath = ResolveStructuralMaterialSpriteAssetPath(
                part.MaterialId.Value,
                part.PartId.Value,
                defs);
            if (!string.IsNullOrEmpty(matPath))
                return matPath;
        }
        else
        {
            var variantPath = ResolveVisualVariantAssetPath(partDef, part.PartId.Value);
            if (!string.IsNullOrEmpty(variantPath))
                return variantPath;
        }

        return partDef.DefaultSprite?.AssetPath;
    }

    /// <summary>
    /// Dungeon key art from <c>KeyGraphic:N</c> item tag (same paths as inventory preview).
    /// </summary>
    public static string? ResolveDungeonKeySpritePath(IReadOnlyList<string>? itemTags)
    {
        var graphicIndex = 0;
        if (itemTags is not null)
        {
            var keyGraphicTag = itemTags.FirstOrDefault(t =>
                t.StartsWith("KeyGraphic:", StringComparison.OrdinalIgnoreCase));
            if (keyGraphicTag is not null)
            {
                var parts = keyGraphicTag.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[1], out var idx))
                    graphicIndex = Math.Clamp(idx, 0, 2);
            }
        }

        return $"Images/Dungeon/Items/Keys/Key{graphicIndex + 1}";
    }

    /// <summary>
    /// Picks one variant asset path deterministically from <paramref name="partInstanceId"/>, or null when none.
    /// </summary>
    public static string? ResolveVisualVariantAssetPath(PartDef partDef, Guid partInstanceId)
    {
        ArgumentNullException.ThrowIfNull(partDef);
        var variants = partDef.VisualVariants;
        if (variants is null || variants.Count == 0)
            return null;

        var idx = (int)((uint)partInstanceId.GetHashCode()
                        ^ (uint)StringComparer.OrdinalIgnoreCase.GetHashCode(partDef.Id.Value))
                  % variants.Count;
        if (idx < 0)
            idx += variants.Count;

        var path = variants[idx].AssetPath;
        return string.IsNullOrEmpty(path) ? null : path;
    }
}

using System;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

/// <summary>
/// Engine-agnostic floor drop draw/pickup sizes from SI part extents and <see cref="WorldLayoutConstants"/>.
/// </summary>
public static class FloorDropDisplayMetrics
{
    public const float MinHalfExtentTiles = 0.01f;

    /// <summary>Minimum half-extent for dungeon keys on the floor so art stays visible.</summary>
    public const float MinKeyHalfExtentTiles = 0.12f;

    /// <summary>Fallback half-extent when item span cannot be resolved (0.5 m cube).</summary>
    public const float FallbackItemHalfExtentTiles =
        0.5f * 0.5f / WorldLayoutConstants.DefinitionMetresPerWorldTile;

    /// <summary>
    /// Half-extent in world tiles for a placed item from its assembly AABB (metres).
    /// </summary>
    public static float ComputeItemHalfExtentTiles(ItemInstance? item)
    {
        if (item is null || item.Parts.Count == 0)
            return Math.Max(FallbackItemHalfExtentTiles, MinHalfExtentTiles);

        if (!WeaponAssemblyBounds.TryGetUnionAabbPx(item, out var minX, out var minY, out var maxX, out var maxY))
            return Math.Max(FallbackItemHalfExtentTiles, MinHalfExtentTiles);

        var spanMetres = WeaponAssemblyBounds.GetLargestSpanPx(minX, minY, maxX, maxY);
        if (spanMetres <= 0f)
            return Math.Max(FallbackItemHalfExtentTiles, MinHalfExtentTiles);

        var half = 0.5f * spanMetres / WorldLayoutConstants.DefinitionMetresPerWorldTile;
        half = Math.Max(half, MinHalfExtentTiles);
        if (IsDungeonKeyItem(item))
            half = Math.Max(half, MinKeyHalfExtentTiles);
        return half;
    }

    /// <summary>True when the item is tagged as a dungeon key.</summary>
    public static bool IsDungeonKeyItem(ItemInstance? item) =>
        item?.Tags.Any(t => t.Equals("key", StringComparison.OrdinalIgnoreCase)) == true;

    /// <summary>
    /// Half-extent in world tiles for a severed body part from part-library defaults when available.
    /// </summary>
    public static float ComputeBodyPartHalfExtentTiles(
        BodyPartType partType,
        IDefinitionStore? definitionStore = null,
        DefinitionId? partDefinitionId = null)
    {
        if (definitionStore is not null
            && partDefinitionId is { } partId
            && definitionStore.TryGetPart(partId, out var partDef))
        {
            var spanMetres = Math.Max(partDef.DefaultWidth, partDef.DefaultHeight);
            if (spanMetres > 0)
            {
                var half = 0.5f * (float)spanMetres / WorldLayoutConstants.DefinitionMetresPerWorldTile;
                return Math.Max(half, MinHalfExtentTiles);
            }
        }

        var defaultSpanMetres = GetDefaultBodyPartSpanMetres(partType);
        var fallbackHalf = 0.5f * defaultSpanMetres / WorldLayoutConstants.DefinitionMetresPerWorldTile;
        return Math.Max(fallbackHalf, MinHalfExtentTiles);
    }

    /// <summary>Draw size in pixels from tile half-extent and segment tile size.</summary>
    public static int ComputeDrawPixels(float halfExtentTiles, float tileSizePx) =>
        Math.Max(1, (int)Math.Round(2f * halfExtentTiles * tileSizePx));

    private static float GetDefaultBodyPartSpanMetres(BodyPartType partType) =>
        partType switch
        {
            BodyPartType.Torso => 0.5f,
            BodyPartType.Head => 0.35f,
            BodyPartType.UpperLeg or BodyPartType.LowerLeg => 0.45f,
            BodyPartType.UpperArm or BodyPartType.LowerArm => 0.4f,
            BodyPartType.Hand or BodyPartType.Foot => 0.25f,
            BodyPartType.Ear or BodyPartType.Nose => 0.12f,
            BodyPartType.Eye => 0.08f,
            BodyPartType.Finger or BodyPartType.Toe => 0.06f,
            _ => 0.3f
        };
}

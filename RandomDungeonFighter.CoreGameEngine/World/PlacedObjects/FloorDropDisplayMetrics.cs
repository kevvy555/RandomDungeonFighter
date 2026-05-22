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

    /// <summary>Generous pickup half-extent for keys (click target larger than draw size).</summary>
    public const float MinKeyPickupHalfExtentTiles = 0.28f;

    /// <summary>Torso width in metres used to match creature limb layout norm sizing.</summary>
    public const float ReferenceTorsoWidthMetres = 0.5f;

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
        DefinitionId? partDefinitionId = null) =>
        0.5f * ComputeBodyPartNormSpan(partType, definitionStore, partDefinitionId);

    /// <summary>
    /// Draw size in pixels matching on-creature limb scale:
    /// <c>max(partWidth, partHeight) / torsoWidth * tileSize * creatureSpriteScale</c>.
    /// </summary>
    public static float ComputeBodyPartDrawPixels(
        BodyPartType partType,
        float tileSizePx,
        float creatureSpriteScale = 1f,
        double? widthMetres = null,
        double? heightMetres = null,
        IDefinitionStore? definitionStore = null,
        DefinitionId? partDefinitionId = null,
        double referenceTorsoWidthMetres = ReferenceTorsoWidthMetres)
    {
        var normSpan = ComputeBodyPartNormSpan(
            partType, definitionStore, partDefinitionId, widthMetres, heightMetres, referenceTorsoWidthMetres);
        var bodyPixel = tileSizePx * Math.Max(creatureSpriteScale, 0.01f);
        return Math.Max(8f, normSpan * bodyPixel);
    }

    /// <summary>Norm span relative to torso width (same basis as <c>CreatureBodyLayout</c>).</summary>
    public static float ComputeBodyPartNormSpan(
        BodyPartType partType,
        IDefinitionStore? definitionStore = null,
        DefinitionId? partDefinitionId = null,
        double? widthMetres = null,
        double? heightMetres = null,
        double referenceTorsoWidthMetres = ReferenceTorsoWidthMetres)
    {
        if (widthMetres is > 0 && heightMetres is > 0)
        {
            var torsoW = referenceTorsoWidthMetres > 0 ? referenceTorsoWidthMetres : ReferenceTorsoWidthMetres;
            return (float)(Math.Max(widthMetres.Value, heightMetres.Value) / torsoW);
        }

        if (definitionStore is not null
            && partDefinitionId is { } partId
            && definitionStore.TryGetPart(partId, out var partDef))
        {
            var spanMetres = Math.Max(partDef.DefaultWidth, partDef.DefaultHeight);
            if (spanMetres > 0)
            {
                var torsoW = referenceTorsoWidthMetres > 0 ? referenceTorsoWidthMetres : ReferenceTorsoWidthMetres;
                return (float)(spanMetres / torsoW);
            }
        }

        var (w, h) = GetDefaultBodyPartExtentsMetres(partType);
        var refTorso = referenceTorsoWidthMetres > 0 ? referenceTorsoWidthMetres : ReferenceTorsoWidthMetres;
        return (float)(Math.Max(w, h) / refTorso);
    }

    /// <summary>Half-extent in tiles for floor pickup hit tests (items).</summary>
    public static float ComputeItemPickupHalfExtentTiles(ItemInstance? item)
    {
        var half = ComputeItemHalfExtentTiles(item);
        if (IsDungeonKeyItem(item))
            half = Math.Max(half, MinKeyPickupHalfExtentTiles);
        return half;
    }

    /// <summary>Draw size in pixels from tile half-extent and segment tile size.</summary>
    public static int ComputeDrawPixels(float halfExtentTiles, float tileSizePx) =>
        Math.Max(1, (int)Math.Round(2f * halfExtentTiles * tileSizePx));

    private static (double Width, double Height) GetDefaultBodyPartExtentsMetres(BodyPartType partType) =>
        partType switch
        {
            BodyPartType.Torso => (0.5, 0.5),
            BodyPartType.Head => (0.35, 0.35),
            BodyPartType.UpperLeg or BodyPartType.LowerLeg => (0.22, 0.45),
            BodyPartType.UpperArm or BodyPartType.LowerArm => (0.18, 0.4),
            BodyPartType.Hand => (0.14, 0.22),
            BodyPartType.Foot => (0.2, 0.28),
            BodyPartType.Ear or BodyPartType.Nose => (0.12, 0.12),
            BodyPartType.Eye => (0.08, 0.08),
            BodyPartType.Finger => (0.04, 0.1),
            BodyPartType.Toe => (0.05, 0.08),
            _ => (0.2, 0.3)
        };
}

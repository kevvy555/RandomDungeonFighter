using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services.Models;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.Services.Rendering;

internal static class FloorDropDepthFilter
{
    public static bool MatchesDepth(int objectDepthLevel, int renderDepthLevel) =>
        objectDepthLevel == renderDepthLevel;
}

internal sealed class FloorDropRenderer
{
    private readonly GameSessionController _sessionController;
    private readonly IDefinitionStore? _definitionStore;
    private readonly MonsterService? _monsterService;
    private readonly List<DroppedPart> _droppedParts;
    private readonly List<DroppedLimb> _droppedLimbs;
    private readonly Dictionary<EntityId, Texture2D?> _droppedWeaponTextures;
    private readonly Func<float> _getTileSize;
    private readonly Func<Texture2D?> _getPx;
    private readonly Func<SpriteFont?> _getFont;
    private readonly Func<DefinitionId, Texture2D?>? _getMaterialTexture;
    private ItemRenderer? _itemRenderer;
    private Color[][]? _splatMasks;
    private readonly Dictionary<(string matId, int maskIdx), Texture2D> _compositedChunks = new();
    private readonly Dictionary<string, Color[]> _materialPixelCache = new();
    private Texture2D? _fallbackSplatTexture;

    public FloorDropRenderer(
        GameSessionController sessionController,
        IDefinitionStore? definitionStore,
        MonsterService? monsterService,
        List<DroppedPart> droppedParts,
        List<DroppedLimb> droppedLimbs,
        Dictionary<EntityId, Texture2D?> droppedWeaponTextures,
        Func<float> getTileSize,
        Func<Texture2D?> getPx,
        Func<SpriteFont?> getFont,
        Func<DefinitionId, Texture2D?>? getMaterialTexture = null)
    {
        _sessionController = sessionController;
        _definitionStore = definitionStore;
        _monsterService = monsterService;
        _droppedParts = droppedParts;
        _droppedLimbs = droppedLimbs;
        _droppedWeaponTextures = droppedWeaponTextures;
        _getTileSize = getTileSize;
        _getPx = getPx;
        _getFont = getFont;
        _getMaterialTexture = getMaterialTexture;
    }

    public void DrawDroppedParts(SpriteBatch sb, Vector2 origin, long segX, long segY, int segSize, int depthLevel, int dungeonIndex)
    {
        if (_droppedParts.Count == 0) return;
        var px = _getPx();
        if (px is null) return;

        var tileSize = _getTileSize();
        var dropSize = (int)(tileSize * 0.5f);
        var halfDrop = dropSize / 2;

        foreach (var drop in _droppedParts)
        {
            if (drop.DepthLevel != depthLevel || drop.DungeonIndex != dungeonIndex || !drop.IsActive) continue;

            var localX = drop.WorldX - segX * segSize;
            var localY = drop.WorldY - segY * segSize;
            var screenX = origin.X + localX * tileSize - halfDrop;
            var screenY = origin.Y + localY * tileSize - halfDrop;
            var rect = new Rectangle((int)screenX, (int)screenY, dropSize, dropSize);

            if (drop.Texture is not null)
                sb.Draw(drop.Texture, rect, Color.White);
            else
            {
                var font = _getFont();
                if (font is not null)
                    MissingTextureRenderer.Draw(sb, px, font, drop.Part.PartId.ToString(), rect);
                else
                    sb.Draw(px, rect, Color.OrangeRed);
            }
        }
    }

    public void DrawFloorChunks(SpriteBatch sb, Vector2 origin)
    {
        var digState = _sessionController.CurrentDigState;
        if (digState is null || digState.ResourceChunks.Count == 0) return;
        var layout = digState.DungeonLayout;
        if (layout is null) return;
        var px = _getPx();
        if (px is null) return;

        var tileSize = _getTileSize();
        var seg = _sessionController.World.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
        var depthLevel = layout.ResolveLevelIndex(playerAbsZ);
        if (depthLevel < 0) return;

        EnsureSplatMasks(sb.GraphicsDevice);

        foreach (var chunk in digState.ResourceChunks)
        {
            if (!chunk.IsActive) continue;
            var chunkLevel = layout.ResolveLevelIndex((long)System.Math.Round(chunk.Z));
            if (chunkLevel != depthLevel) continue;

            var localX = chunk.X - seg.SegX * segSize;
            var localY = chunk.Y - seg.SegY * segSize;

            var sideMetres = Math.Cbrt(Math.Max(0.0, chunk.Volume));
            var tileFraction = sideMetres / WorldLayoutConstants.DefinitionMetresPerWorldTile;
            var dropSize = Math.Max(1, (int)Math.Round(tileSize * tileFraction));
            var halfDrop = dropSize / 2;

            var screenX = origin.X + localX * tileSize - halfDrop;
            var screenY = origin.Y + localY * tileSize - halfDrop;
            var rect = new Rectangle((int)screenX, (int)screenY, dropSize, dropSize);

            // Pick a deterministic mask variant based on chunk position
            var maskIndex = Math.Abs(HashChunkSeed(chunk.X, chunk.Y)) % _splatMasks!.Length;

            var matTex = _getMaterialTexture?.Invoke(chunk.MaterialId);
            if (matTex is not null)
            {
                var composited = GetCompositedChunkTexture(
                    sb.GraphicsDevice, matTex, chunk.MaterialId.Value, maskIndex);
                sb.Draw(composited, rect, Color.White);
            }
            else if (_fallbackSplatTexture is not null)
            {
                sb.Draw(_fallbackSplatTexture, rect, Color.Gold);
            }
            else
            {
                sb.Draw(px, rect, Color.Gold);
            }
        }
    }

    private static int HashChunkSeed(float x, float y)
    {
        unchecked
        {
            var hx = (int)(x * 1000f);
            var hy = (int)(y * 1000f);
            return hx * 374761393 + hy * 668265263 + 17;
        }
    }

    /// <summary>
    /// Returns a cached Texture2D of the material texture masked by the given splatter shape.
    /// </summary>
    private Texture2D GetCompositedChunkTexture(GraphicsDevice device, Texture2D materialTex, string materialId, int maskIndex)
    {
        var key = (materialId, maskIndex);
        if (_compositedChunks.TryGetValue(key, out var cached))
            return cached;

        const int size = SplatMaskSize;

        if (!_materialPixelCache.TryGetValue(materialId, out var matPixels))
        {
            matPixels = new Color[materialTex.Width * materialTex.Height];
            materialTex.GetData(matPixels);
            _materialPixelCache[materialId] = matPixels;
        }

        var mask = _splatMasks![maskIndex];
        var result = new Color[size * size];

        for (var i = 0; i < size * size; i++)
        {
            var mx = i % size * materialTex.Width / size;
            var my = i / size * materialTex.Height / size;
            var matColor = matPixels[my * materialTex.Width + mx];
            var maskAlpha = mask[i].A;
            result[i] = maskAlpha == 0
                ? Color.Transparent
                : new Color(matColor.R, matColor.G, matColor.B, (byte)(matColor.A * maskAlpha / 255));
        }

        var tex = new Texture2D(device, size, size);
        tex.SetData(result);
        _compositedChunks[key] = tex;
        return tex;
    }

    private const int SplatMaskSize = 48;
    private const int SplatVariants = 8;

    /// <summary>
    /// Lazily generates procedural splatter-shaped alpha masks â€” irregular blobs
    /// produced by clusters of overlapping circles (same algorithm as blood splatters).
    /// Also creates a fallback splatter texture for chunks without a material texture.
    /// </summary>
    private void EnsureSplatMasks(GraphicsDevice device)
    {
        if (_splatMasks is not null) return;

        _splatMasks = new Color[SplatVariants][];
        var alphaMasks = ProceduralSplatMaskFactory.BuildAlphaMasks(SplatMaskSize, SplatVariants);
        for (var v = 0; v < SplatVariants; v++)
        {
            var src = alphaMasks[v];
            var dst = new Color[SplatMaskSize * SplatMaskSize];
            for (var i = 0; i < dst.Length; i++)
                dst[i] = src[i] == 0 ? Color.Transparent : Color.White;
            _splatMasks[v] = dst;
        }

        // Build a fallback splatter texture (white blobs) for tinting when no material tex exists
        var fb = new Color[SplatMaskSize * SplatMaskSize];
        Array.Copy(_splatMasks[0], fb, fb.Length);
        _fallbackSplatTexture = new Texture2D(device, SplatMaskSize, SplatMaskSize);
        _fallbackSplatTexture.SetData(fb);
    }

    public void DrawDroppedWeapons(SpriteBatch sb, Vector2 origin,
        int depthLevel, long segX, long segY, int segSize, Func<string, Texture2D?> tryLoadTexture)
    {
        if (_monsterService is null || _monsterService.DroppedItems.Count == 0) return;
        var px = _getPx();
        if (px is null || _definitionStore is null) return;

        _itemRenderer ??= new ItemRenderer(_definitionStore);

        var tileSize = _getTileSize();
        // Fallback drop size for keys and items without parts.
        var dropSize = (int)(tileSize * 0.5f);
        var halfDrop = dropSize / 2;
        // Texture resolution matches the held-weapon path in DungeonTileRenderer.
        const int weaponTexSize = 128;

        foreach (var drop in _monsterService.DroppedItems)
        {
            if (drop.DepthLevel != depthLevel || !drop.IsActive) continue;

            var item = _monsterService.ItemStorage?.GetItem(drop.ItemId);

            if (!_droppedWeaponTextures.TryGetValue(drop.ItemId, out var tex))
            {
                if (item is not null)
                {
                    var keyGraphicTag = item.Tags.FirstOrDefault(t =>
                        t.StartsWith("KeyGraphic:", StringComparison.OrdinalIgnoreCase));
                    if (keyGraphicTag is not null || item.Tags.Contains("key") || item.Tags.Contains("Key"))
                    {
                        var graphicIndex = 0;
                        if (keyGraphicTag is not null)
                        {
                            var parts = keyGraphicTag.Split(':');
                            if (parts.Length == 2 && int.TryParse(parts[1], out var idx))
                                graphicIndex = idx;
                        }
                        tex = tryLoadTexture($"Images/Dungeon/Items/Keys/Key{graphicIndex + 1}");
                    }
                    else if (item.Parts.Count > 0)
                    {
                        // Use the same texture resolution as the held-weapon path so the
                        // scaling formula below produces an identical visual result.
                        tex = _itemRenderer.RenderItem(item, weaponTexSize, weaponTexSize);
                    }
                }
                _droppedWeaponTextures[drop.ItemId] = tex;
            }

            var localX = drop.X - segX * segSize;
            var localY = drop.Y - segY * segSize;
            var center = new Vector2(origin.X + localX * tileSize, origin.Y + localY * tileSize);

            if (tex is not null)
            {
                // Mirror DrawHeldItem exactly:
                //   targetMax = bodyPixelWidth * weaponScale
                // where bodyPixelWidth = tileSize (creatureSpriteScale = 1)
                // and weaponScale = assemblySpan / DefinitionMetresPerWorldTile.
                var weaponScale = item is not null
                    ? HeldItemLimbDisplayScale.Compute(_definitionStore, item, WorldLayoutConstants.DefinitionMetresPerWorldTile)
                    : 1f;
                var targetMax = tileSize * weaponScale;
                var texMax = (float)Math.Max(tex.Width, tex.Height);
                var uniform = targetMax / Math.Max(texMax, 1f);

                var texOrigin = new Vector2(tex.Width / 2f, tex.Height / 2f);
                sb.Draw(tex, center, null, Color.White, drop.Rotation, texOrigin, uniform, SpriteEffects.None, 0f);
            }
            else
            {
                var screenX = center.X - halfDrop;
                var screenY = center.Y - halfDrop;
                var rect = new Rectangle((int)screenX, (int)screenY, dropSize, dropSize);
                var font = _getFont();
                var itemName = item?.Name ?? "item";
                if (font is not null)
                    MissingTextureRenderer.Draw(sb, px, font, itemName, rect);
                else
                    sb.Draw(px, rect, Color.OrangeRed);
            }
        }
    }

    public void DrawDroppedLimbs(SpriteBatch sb, Vector2 origin, long segX, long segY, int segSize, int depthLevel)
    {
        var px = _getPx();
        if (px is null) return;

        var tileSize = _getTileSize();

        var digState = _sessionController.CurrentDigState;
        if (digState is not null)
        {
            foreach (var limb in digState.PlacedObjects)
            {
                if (!limb.IsActive || limb.DepthLevel != depthLevel) continue;
                if (!limb.Category.HasFlag(PlacedObjectCategory.BodyPart)) continue;

                // Convert absolute world coords to local segment-relative tile coords
                var localX = limb.Position.X - segX * segSize;
                var localY = limb.Position.Y - segY * segSize;

                var partType = Enum.TryParse<BodyPartType>(limb.PartType, out var parsed)
                    ? parsed
                    : BodyPartType.Head;
                var drawSize = SeveredLimbManager.PartTypeToSize(partType);
                var halfSize = drawSize * 0.5f;
                var screenX = origin.X + localX * tileSize - halfSize;
                var screenY = origin.Y + localY * tileSize - halfSize;
                var rect = new Rectangle((int)screenX, (int)screenY, (int)drawSize, (int)drawSize);

                sb.Draw(px, rect, SeveredLimbManager.GetPartColor(partType));
            }
        }

        // Fallback floor limbs used when gameplay mode has no dungeon PlacedObject sink (e.g. arena).
        foreach (var limb in _droppedLimbs)
        {
            if (limb.DepthLevel != depthLevel) continue;

            var localX = limb.WorldX - segX * segSize;
            var localY = limb.WorldY - segY * segSize;
            var drawSize = limb.DrawSize > 0f ? limb.DrawSize : SeveredLimbManager.PartTypeToSize(limb.PartType);
            var halfSize = drawSize * 0.5f;
            var screenX = origin.X + localX * tileSize - halfSize;
            var screenY = origin.Y + localY * tileSize - halfSize;
            var rect = new Rectangle((int)screenX, (int)screenY, Math.Max(1, (int)drawSize), Math.Max(1, (int)drawSize));

            if (limb.Texture is not null)
                sb.Draw(limb.Texture, rect, Color.White);
            else
                sb.Draw(px, rect, SeveredLimbManager.GetPartColor(limb.PartType));
        }
    }

    /// <summary>
    /// Renders all active PlacedObject items on the floor for the current depth/dungeon.
    /// </summary>
    public void DrawPlacedObjects(SpriteBatch sb, Vector2 origin,
        int depthLevel, int dungeonIndex, long segX, long segY, int segSize)
    {
        var digState = _sessionController.CurrentDigState;
        if (digState is null || digState.PlacedObjects.Count == 0) return;

        var px = _getPx();
        if (px is null) return;

        var tileSize = _getTileSize();
        const int drawSize = 24;
        const int halfDraw = drawSize / 2;

        foreach (var obj in digState.PlacedObjects)
        {
            if (!obj.IsActive) continue;
            if (obj.DepthLevel != depthLevel || obj.DungeonIndex != dungeonIndex) continue;
            if (!obj.Category.HasFlag(PlacedObjectCategory.Item)) continue;

            var localX = obj.Position.X - (segX * segSize);
            var localY = obj.Position.Y - (segY * segSize);
            var screenX = origin.X + localX * tileSize - halfDraw;
            var screenY = origin.Y + localY * tileSize - halfDraw;
            var rect = new Rectangle((int)screenX, (int)screenY, drawSize, drawSize);

            var font = _getFont();
            if (font is not null)
                MissingTextureRenderer.Draw(sb, px, font, obj.DisplayName.Length > 0 ? obj.DisplayName : "?", rect);
            else
                sb.Draw(px, rect, Color.Goldenrod);
        }
    }

}

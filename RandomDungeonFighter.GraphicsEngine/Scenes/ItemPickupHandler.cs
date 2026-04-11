using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Handles floor-item rendering (dropped parts, dropped weapons) and right-click
/// pickup for parts, weapons, and keys looted from corpses.
/// </summary>
internal sealed class ItemPickupHandler
{
    private readonly GameSessionController _sessionController;
    private readonly CharacterService _characterService;
    private readonly IDefinitionStore? _definitionStore;
    private readonly MonsterService? _monsterService;
    private readonly FloatingTextManager _floatingTextMgr;
    private readonly List<DroppedPart> _droppedParts;
    private readonly List<DroppedLimb> _droppedLimbs;
    private readonly List<DroppedLimb> _pickedUpLimbs = new();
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

    public ItemPickupHandler(
        GameSessionController sessionController,
        CharacterService characterService,
        IDefinitionStore? definitionStore,
        MonsterService? monsterService,
        FloatingTextManager floatingTextMgr,
        List<DroppedPart> droppedParts,
        List<DroppedLimb> droppedLimbs,
        Dictionary<EntityId, Texture2D?> droppedWeaponTextures,
        Func<float> getTileSize,
        Func<Texture2D?> getPx,
        Func<SpriteFont?> getFont,
        Func<DefinitionId, Texture2D?>? getMaterialTexture = null)
    {
        _sessionController = sessionController;
        _characterService = characterService;
        _definitionStore = definitionStore;
        _monsterService = monsterService;
        _floatingTextMgr = floatingTextMgr;
        _droppedParts = droppedParts;
        _droppedLimbs = droppedLimbs;
        _droppedWeaponTextures = droppedWeaponTextures;
        _getTileSize = getTileSize;
        _getPx = getPx;
        _getFont = getFont;
        _getMaterialTexture = getMaterialTexture;
    }

    // ── Rendering ─────────────────────────────────────────────────────────────

    /// <summary>All severed limbs the player has picked up from the floor this session.</summary>
    public IReadOnlyList<DroppedLimb> PickedUpLimbs => _pickedUpLimbs;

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

        const double minVolume = 0.0001;
        const double maxVolume = 0.01;
        const float minScale = 0.2f;
        const float maxScale = 0.8f;

        foreach (var chunk in digState.ResourceChunks)
        {
            if (!chunk.IsActive) continue;
            var chunkLevel = layout.ResolveLevelIndex((long)System.Math.Round(chunk.Z));
            if (chunkLevel != depthLevel) continue;

            var localX = chunk.X - seg.SegX * segSize;
            var localY = chunk.Y - seg.SegY * segSize;

            var volume = chunk.Volume;
            var t = (float)Math.Clamp((volume - minVolume) / (maxVolume - minVolume), 0.0, 1.0);
            var scale = minScale + t * (maxScale - minScale);
            var dropSize = Math.Max(4, (int)(tileSize * scale));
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
    /// Lazily generates procedural splatter-shaped alpha masks — irregular blobs
    /// produced by clusters of overlapping circles (same algorithm as blood splatters).
    /// Also creates a fallback splatter texture for chunks without a material texture.
    /// </summary>
    private void EnsureSplatMasks(GraphicsDevice device)
    {
        if (_splatMasks is not null) return;

        _splatMasks = new Color[SplatVariants][];

        for (var v = 0; v < SplatVariants; v++)
        {
            var data = new Color[SplatMaskSize * SplatMaskSize];
            var rng = new System.Random(0xDEAD + v * 7919);

            var center = SplatMaskSize / 2f;
            var halfSize = center * 0.8f;
            var splatCount = 5 + rng.Next(4);

            for (var s = 0; s < splatCount; s++)
            {
                var ox = (float)(rng.NextDouble() * 2 - 1) * halfSize;
                var oy = (float)(rng.NextDouble() * 2 - 1) * halfSize;
                var clusterCount = 2 + rng.Next(3);
                var blobRadius = SplatMaskSize * 0.15f;

                for (var j = 0; j < clusterCount; j++)
                {
                    var blobOx = (float)(rng.NextDouble() * 2 - 1) * blobRadius;
                    var blobOy = (float)(rng.NextDouble() * 2 - 1) * blobRadius;
                    var blobW = blobRadius + (float)rng.NextDouble() * blobRadius;
                    var blobH = blobRadius + (float)rng.NextDouble() * blobRadius;
                    var cx = center + ox + blobOx;
                    var cy = center + oy + blobOy;

                    for (var py = 0; py < SplatMaskSize; py++)
                    for (var px = 0; px < SplatMaskSize; px++)
                    {
                        var dx = (px - cx) / blobW;
                        var dy = (py - cy) / blobH;
                        if (dx * dx + dy * dy <= 1f)
                            data[py * SplatMaskSize + px] = Color.White;
                    }
                }
            }

            _splatMasks[v] = data;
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
        var dropSize = (int)(tileSize * 0.5f);
        var halfDrop = dropSize / 2;

        foreach (var drop in _monsterService.DroppedItems)
        {
            if (drop.DepthLevel != depthLevel || !drop.IsActive) continue;

            if (!_droppedWeaponTextures.TryGetValue(drop.ItemId, out var tex))
            {
                var item = _monsterService.ItemStorage?.GetItem(drop.ItemId);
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
                        tex = _itemRenderer.RenderItem(item, 64, 64);
                    }
                }
                _droppedWeaponTextures[drop.ItemId] = tex;
            }

            var localX = drop.X - segX * segSize;
            var localY = drop.Y - segY * segSize;
            var screenX = origin.X + localX * tileSize - halfDrop;
            var screenY = origin.Y + localY * tileSize - halfDrop;
            var rect = new Rectangle((int)screenX, (int)screenY, dropSize, dropSize);

            if (tex is not null)
                sb.Draw(tex, rect, Color.White);
            else
            {
                var font = _getFont();
                var itemName = _monsterService.ItemStorage?.GetItem(drop.ItemId)?.Name ?? "item";
                if (font is not null)
                    MissingTextureRenderer.Draw(sb, px, font, itemName, rect);
                else
                    sb.Draw(px, rect, Color.OrangeRed);
            }
        }
    }

    // ── Pickup interaction ────────────────────────────────────────────────────

    public bool TryPickupDroppedPart(Vector2 canvasClickPos)
    {
        if (_droppedParts.Count == 0 || _definitionStore is null) return false;

        var world = _sessionController.World;
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        const float pickupRadius = 1.2f;

        for (var i = _droppedParts.Count - 1; i >= 0; i--)
        {
            var drop = _droppedParts[i];
            var localX = (float)(drop.WorldX - seg.SegX * segSize);
            var localY = (float)(drop.WorldY - seg.SegY * segSize);
            var dx = canvasClickPos.X - localX;
            var dy = canvasClickPos.Y - localY;
            if (dx * dx + dy * dy > pickupRadius * pickupRadius) continue;

            var character = _characterService.GetCurrentCharacter();
            if (character is not null)
            {
                var partId = drop.Part.PartId;
                var defVersion = _definitionStore.DefinitionVersion;
                var schemaVersion = new SchemaVersion(1);
                var itemId = EntityId.New();

                var salvageItem = new ItemInstance(schemaVersion, defVersion, itemId, partId);
                salvageItem.Parts[partId] = drop.Part;
                salvageItem.Name = "Salvaged Part";
                salvageItem.OwnerCharacterId = character.Id;
                salvageItem.LifecycleState = ItemLifecycleState.Finalized;

                _characterService.StoreItemForCurrentCharacter(salvageItem);
                SpawnMsg("Picked up part!");
            }
            else
            {
                SpawnMsg("Picked up broken part!");
            }

            drop.Texture?.Dispose();
            _droppedParts.RemoveAt(i);
            return true;
        }

        return false;
    }

    public bool TryLootCorpse(Vector2 localClickPos)
    {
        if (_monsterService is null) return false;

        var world = _sessionController.World;
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var digState = _sessionController.CurrentDigState;
        if (digState?.DungeonLayout is null) return false;

        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
        var depthLevel = digState.DungeonLayout.ResolveLevelIndex(playerAbsZ);
        if (depthLevel < 0) return false;

        const float lootRadius = 1.5f;

        foreach (var corpse in _monsterService.Corpses)
        {
            if (!corpse.IsActive || corpse.DepthLevel != depthLevel) continue;
            if (corpse.CarriedItemIds.Count == 0 && corpse.CarriedChunks.Count == 0) continue;

            var localX = (float)(corpse.X - seg.SegX * segSize);
            var localY = (float)(corpse.Y - seg.SegY * segSize);
            var dx = localClickPos.X - localX;
            var dy = localClickPos.Y - localY;
            if (dx * dx + dy * dy > lootRadius * lootRadius) continue;

            var character = _characterService.GetCurrentCharacter();
            var lootedAny = false;
            var msgOffset = 0;

            // Loot all carried items (keys, weapons, etc.)
            foreach (var itemId in corpse.CarriedItemIds)
            {
                if (character is not null)
                {
                    var item = _characterService.ItemStorage.GetItem(itemId);
                    if (item is not null)
                    {
                        item.OwnerCharacterId = character.Id;
                        _characterService.StoreItemForCurrentCharacter(item);

                        var label = item.Tags.Contains("key") || item.Tags.Contains("Key")
                            ? "Found Key"
                            : $"Looted {item.Name}";
                        SpawnMsgOffset(label, msgOffset);
                        msgOffset++;
                    }
                }
                lootedAny = true;
            }
            corpse.CarriedItemIds.Clear();

            // Loot all carried resource chunks
            foreach (var chunk in corpse.CarriedChunks)
            {
                _characterService.AddResourceChunkToCurrentCharacter(chunk);
                var chunkName = !string.IsNullOrEmpty(chunk.Name) ? chunk.Name : "Resource";
                SpawnMsgOffset($"Looted {chunkName}", msgOffset);
                msgOffset++;
                lootedAny = true;
            }
            corpse.CarriedChunks.Clear();

            if (lootedAny)
                return true;
        }

        return false;
    }

    public bool TryPickupDroppedWeapon(Vector2 localClickPos)
    {
        if (_monsterService is null || _monsterService.DroppedItems.Count == 0) return false;

        var world = _sessionController.World;
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        const float pickupRadius = 1.5f;

        var items = _monsterService.DroppedItems;
        for (var i = items.Count - 1; i >= 0; i--)
        {
            var drop = items[i];
            if (!drop.IsActive) continue;

            var localX = (float)(drop.X - seg.SegX * segSize);
            var localY = (float)(drop.Y - seg.SegY * segSize);
            var dx = localClickPos.X - localX;
            var dy = localClickPos.Y - localY;
            if (dx * dx + dy * dy > pickupRadius * pickupRadius) continue;

            var character = _characterService.GetCurrentCharacter();
            if (character is not null && _monsterService.ItemStorage is not null)
            {
                var item = _monsterService.ItemStorage.GetItem(drop.ItemId);
                if (item is not null)
                {
                    item.OwnerCharacterId = character.Id;
                    _characterService.StoreItemForCurrentCharacter(item);

                    if (drop.SourceSpeciesId == "key" || item.Tags.Contains("key"))
                        SpawnMsg("Picked up key");
                    else
                        SpawnMsg($"Picked up {item.Name}!");
                }
                else
                {
                    SpawnMsg("Picked up weapon!");
                }
            }

            if (_droppedWeaponTextures.TryGetValue(drop.ItemId, out var tex))
            {
                tex?.Dispose();
                _droppedWeaponTextures.Remove(drop.ItemId);
            }

            _monsterService.RemoveDroppedItem(i);
            return true;
        }

        return false;
    }

    public bool TryPickupFloorChunk(Vector2 localClickPos)
    {
        var digState = _sessionController.CurrentDigState;
        if (digState is null || digState.ResourceChunks.Count == 0) return false;
        var layout = digState.DungeonLayout;
        if (layout is null) return false;

        var seg = _sessionController.World.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
        var depthLevel = layout.ResolveLevelIndex(playerAbsZ);
        if (depthLevel < 0) return false;

        const float pickupRadius = 1.2f;
        var chunks = digState.ResourceChunks;
        for (var i = chunks.Count - 1; i >= 0; i--)
        {
            var chunk = chunks[i];
            if (!chunk.IsActive) continue;
            var chunkLevel = layout.ResolveLevelIndex((long)System.Math.Round(chunk.Z));
            if (chunkLevel != depthLevel) continue;

            var localX = (float)(chunk.X - seg.SegX * segSize);
            var localY = (float)(chunk.Y - seg.SegY * segSize);
            var dx = localClickPos.X - localX;
            var dy = localClickPos.Y - localY;
            if (dx * dx + dy * dy > pickupRadius * pickupRadius) continue;

            _characterService.AddResourceChunkToCurrentCharacter(chunk);
            chunks.RemoveAt(i);
            SpawnMsg("Picked up resource!");
            return true;
        }

        return false;
    }

    // ── Severed limbs on the floor ──────────────────────────────────────────

    public void DrawDroppedLimbs(SpriteBatch sb, Vector2 origin, long segX, long segY, int segSize, int depthLevel)
    {
        if (_droppedLimbs.Count == 0) return;
        var px = _getPx();
        if (px is null) return;

        var tileSize = _getTileSize();

        foreach (var limb in _droppedLimbs)
        {
            if (limb.DepthLevel != depthLevel) continue;

            // Convert absolute world coords to local segment-relative tile coords
            var localX = limb.WorldX - segX * segSize;
            var localY = limb.WorldY - segY * segSize;

            var halfSize = limb.DrawSize * 0.5f;
            var screenX = origin.X + localX * tileSize - halfSize;
            var screenY = origin.Y + localY * tileSize - halfSize;
            var rect = new Rectangle((int)screenX, (int)screenY, (int)limb.DrawSize, (int)limb.DrawSize);

            if (limb.Texture is not null)
                sb.Draw(limb.Texture, rect, Color.White);
            else
                sb.Draw(px, rect, SeveredLimbManager.GetPartColor(limb.PartType));
        }
    }

    public bool TryPickupDroppedLimb(Vector2 localClickPos)
    {
        if (_droppedLimbs.Count == 0) return false;

        var world = _sessionController.World;
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        const float pickupRadius = 1.2f;

        for (var i = _droppedLimbs.Count - 1; i >= 0; i--)
        {
            var limb = _droppedLimbs[i];
            // Convert absolute world coords to segment-local tile coords
            var localX = (float)(limb.WorldX - seg.SegX * segSize);
            var localY = (float)(limb.WorldY - seg.SegY * segSize);
            var dx = localClickPos.X - localX;
            var dy = localClickPos.Y - localY;
            if (dx * dx + dy * dy > pickupRadius * pickupRadius) continue;

            SpawnMsg($"Picked up severed {limb.PartType}!");
            _pickedUpLimbs.Add(limb);
            _droppedLimbs.RemoveAt(i);
            return true;
        }

        return false;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void SpawnMsg(string msg) =>
        _floatingTextMgr.Spawn(msg,
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.35f), lifetime: 1.2f);

    private void SpawnMsgOffset(string msg, int lineIndex) =>
        _floatingTextMgr.Spawn(msg,
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.35f - lineIndex * 20f), lifetime: 1.2f);
}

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
    private readonly Dictionary<EntityId, Texture2D?> _droppedWeaponTextures;
    private readonly Func<float> _getTileSize;
    private readonly Func<Texture2D?> _getPx;
    private ItemRenderer? _itemRenderer;

    public ItemPickupHandler(
        GameSessionController sessionController,
        CharacterService characterService,
        IDefinitionStore? definitionStore,
        MonsterService? monsterService,
        FloatingTextManager floatingTextMgr,
        List<DroppedPart> droppedParts,
        Dictionary<EntityId, Texture2D?> droppedWeaponTextures,
        Func<float> getTileSize,
        Func<Texture2D?> getPx)
    {
        _sessionController = sessionController;
        _characterService = characterService;
        _definitionStore = definitionStore;
        _monsterService = monsterService;
        _floatingTextMgr = floatingTextMgr;
        _droppedParts = droppedParts;
        _droppedWeaponTextures = droppedWeaponTextures;
        _getTileSize = getTileSize;
        _getPx = getPx;
    }

    // ── Rendering ─────────────────────────────────────────────────────────────

    public void DrawDroppedParts(SpriteBatch sb, Vector2 origin)
    {
        if (_droppedParts.Count == 0) return;
        var px = _getPx();
        if (px is null) return;

        var tileSize = _getTileSize();
        var dropSize = (int)(tileSize * 0.5f);
        var halfDrop = dropSize / 2;

        foreach (var drop in _droppedParts)
        {
            var screenX = (int)(origin.X + drop.WorldX * tileSize) - halfDrop;
            var screenY = (int)(origin.Y + drop.WorldY * tileSize) - halfDrop;
            var rect = new Rectangle(screenX, screenY, dropSize, dropSize);

            if (drop.Texture is not null)
                sb.Draw(drop.Texture, rect, Color.White);
            else
                sb.Draw(px, rect, Color.OrangeRed);
        }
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
            var screenX = (int)(origin.X + localX * tileSize) - halfDrop;
            var screenY = (int)(origin.Y + localY * tileSize) - halfDrop;
            var rect = new Rectangle(screenX, screenY, dropSize, dropSize);

            if (tex is not null)
                sb.Draw(tex, rect, Color.White);
            else
                sb.Draw(px, rect, Color.OrangeRed);
        }
    }

    // ── Pickup interaction ────────────────────────────────────────────────────

    public bool TryPickupDroppedPart(Vector2 canvasClickPos)
    {
        if (_droppedParts.Count == 0 || _definitionStore is null) return false;

        const float pickupRadius = 1.2f;

        for (var i = _droppedParts.Count - 1; i >= 0; i--)
        {
            var drop = _droppedParts[i];
            var dx = canvasClickPos.X - drop.WorldX;
            var dy = canvasClickPos.Y - drop.WorldY;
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

    public bool TryLootCorpseKey(Vector2 localClickPos)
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
            if (!corpse.CarriedKeyId.HasValue) continue;

            var localX = (float)(corpse.X - seg.SegX * segSize);
            var localY = (float)(corpse.Y - seg.SegY * segSize);
            var dx = localClickPos.X - localX;
            var dy = localClickPos.Y - localY;
            if (dx * dx + dy * dy > lootRadius * lootRadius) continue;

            var character = _characterService.GetCurrentCharacter();
            if (character is not null)
            {
                var keyItem = _characterService.ItemStorage.GetItem(corpse.CarriedKeyId.Value);
                if (keyItem is not null)
                {
                    keyItem.OwnerCharacterId = character.Id;
                    _characterService.StoreItemForCurrentCharacter(keyItem);
                }
            }

            corpse.CarriedKeyId = null;
            SpawnMsg("Found Key");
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

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void SpawnMsg(string msg) =>
        _floatingTextMgr.Spawn(msg,
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.35f), lifetime: 1.2f);
}

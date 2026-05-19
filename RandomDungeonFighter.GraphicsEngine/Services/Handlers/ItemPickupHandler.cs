using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.GraphicsEngine.Services.Models;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Handles floor-item rendering (dropped parts, dropped weapons) and right-click
/// pickup for parts, weapons, and keys looted from corpses.
/// </summary>
internal sealed class ItemPickupHandler
{
    private readonly GameSessionController _sessionController;
    private readonly CharacterService _characterService;
    private readonly WorldItemPickupService _worldItemPickup;
    private readonly WorldPickupCoordinator _pickupCoordinator;
    private readonly IDefinitionStore? _definitionStore;
    private readonly MonsterService? _monsterService;
    private readonly FloatingTextManager _floatingTextMgr;
    private readonly List<DroppedPart> _droppedParts;
    private readonly List<DroppedLimb> _droppedLimbs;
    private readonly Dictionary<EntityId, Texture2D?> _droppedWeaponTextures;
    private readonly WorldDropService? _worldDropService;
    private readonly Func<float> _getTileSize;
    private readonly Func<float> _getCreatureSpriteScale;
    private readonly Func<Texture2D?> _getPx;
    private readonly Func<SpriteFont?> _getFont;
    private readonly FloorDropRenderer _floorDropRenderer;

    internal FloorDropRenderer FloorRenderer => _floorDropRenderer;

    public ItemPickupHandler(
        GameSessionController sessionController,
        CharacterService characterService,
        WorldItemPickupService worldItemPickup,
        WorldPickupCoordinator pickupCoordinator,
        IDefinitionStore? definitionStore,
        MonsterService? monsterService,
        FloatingTextManager floatingTextMgr,
        List<DroppedPart> droppedParts,
        List<DroppedLimb> droppedLimbs,
        Dictionary<EntityId, Texture2D?> droppedWeaponTextures,
        WorldDropService? worldDropService,
        Func<float> getTileSize,
        Func<float> getCreatureSpriteScale,
        Func<Texture2D?> getPx,
        Func<SpriteFont?> getFont,
        Func<DefinitionId, Texture2D?>? getMaterialTexture = null)
    {
        _sessionController = sessionController;
        _characterService = characterService;
        _worldItemPickup = worldItemPickup ?? throw new ArgumentNullException(nameof(worldItemPickup));
        _pickupCoordinator = pickupCoordinator ?? throw new ArgumentNullException(nameof(pickupCoordinator));
        _definitionStore = definitionStore;
        _monsterService = monsterService;
        _floatingTextMgr = floatingTextMgr;
        _droppedParts = droppedParts;
        _droppedLimbs = droppedLimbs;
        _droppedWeaponTextures = droppedWeaponTextures;
        _worldDropService = worldDropService;
        _getTileSize = getTileSize;
        _getCreatureSpriteScale = getCreatureSpriteScale;
        _getPx = getPx;
        _getFont = getFont;
        _floorDropRenderer = new FloorDropRenderer(
            sessionController,
            definitionStore,
            monsterService,
            droppedParts,
            droppedLimbs,
            droppedWeaponTextures,
            getTileSize,
            getPx,
            getFont,
            getMaterialTexture);
    }

    public void DrawDroppedParts(SpriteBatch sb, Vector2 origin, long segX, long segY, int segSize, int depthLevel, int dungeonIndex) =>
        _floorDropRenderer.DrawDroppedParts(sb, origin, segX, segY, segSize, depthLevel, dungeonIndex);

    public void DrawFloorChunks(SpriteBatch sb, Vector2 origin) =>
        _floorDropRenderer.DrawFloorChunks(sb, origin);

    public void DrawDroppedWeapons(SpriteBatch sb, Vector2 origin, int depthLevel, long segX, long segY, int segSize, Func<string, Texture2D?> tryLoadTexture) =>
        _floorDropRenderer.DrawDroppedWeapons(sb, origin, depthLevel, segX, segY, segSize, tryLoadTexture);

    public void DrawDroppedLimbs(SpriteBatch sb, Vector2 origin, long segX, long segY, int segSize, int depthLevel) =>
        _floorDropRenderer.DrawDroppedLimbs(sb, origin, segX, segY, segSize, depthLevel);

    public void DrawPlacedObjects(SpriteBatch sb, Vector2 origin, int depthLevel, int dungeonIndex, long segX, long segY, int segSize) =>
        _floorDropRenderer.DrawPlacedObjects(sb, origin, depthLevel, dungeonIndex, segX, segY, segSize);

    // -- Pickup interaction (click bounds + topmost draw order) -----------------

    /// <summary>
    /// Picks up the topmost floor object whose drawable bounds contain <paramref name="localClickPos"/>.
    /// </summary>
    public bool TryPickupAtClick(Vector2 localClickPos)
    {
        var target = PickupClickResolver.Resolve(
            localClickPos.X,
            localClickPos.Y,
            _sessionController,
            _monsterService,
            _definitionStore,
            _droppedParts,
            _droppedLimbs,
            _getTileSize(),
            _getCreatureSpriteScale());

        if (target is null)
            return false;

        return target.Value.Kind switch
        {
            PickupClickTargetKind.Corpse => ExecuteCorpsePickup(target.Value, localClickPos),
            PickupClickTargetKind.DroppedPart => ExecuteDroppedPartPickup(target.Value.ListIndex, localClickPos),
            PickupClickTargetKind.DroppedWeapon => ExecuteDroppedWeaponPickup(target.Value, localClickPos),
            PickupClickTargetKind.ResourceChunk => ExecuteResourceChunkPickup(target.Value.ListIndex, localClickPos),
            PickupClickTargetKind.PlacedBodyPart => ExecutePlacedBodyPartPickup(target.Value.ListIndex, localClickPos),
            PickupClickTargetKind.SceneDroppedLimb => ExecuteSceneDroppedLimbPickup(target.Value.ListIndex, localClickPos),
            PickupClickTargetKind.PlacedItem => ExecutePlacedItemPickup(target.Value.ListIndex, localClickPos),
            _ => false
        };
    }

    private bool ExecuteDroppedPartPickup(int index, Vector2 localClickPos)
    {
        if (_definitionStore is null || index < 0 || index >= _droppedParts.Count)
            return false;

        if (!TryBuildPickupContext(localClickPos, PickupClickTargetKind.DroppedPart, index, out _))
            return false;

        var drop = _droppedParts[index];
        var character = _characterService.GetCurrentCharacter();
        var result = _worldItemPickup.TryPickupSalvagePart(character, drop.Part, _definitionStore);
        if (!result.Success)
        {
            SpawnMsg(result.Message);
            return false;
        }

        SpawnMsg(result.Message);
        if (!result.RemoveFromWorld)
            return false;

        drop.Texture?.Dispose();
        _droppedParts.RemoveAt(index);
        return true;
    }

    private bool ExecuteCorpsePickup(PickupClickTarget target, Vector2 localClickPos)
    {
        if (!TryBuildPickupContext(localClickPos, target, out var ctx))
            return false;

        var attempt = _pickupCoordinator.TryCorpseLoot(ctx);
        return ApplyPickupAttempt(attempt, multiLine: true);
    }

    private bool ExecuteDroppedWeaponPickup(PickupClickTarget target, Vector2 localClickPos)
    {
        if (_monsterService is null)
            return false;

        if (!TryBuildPickupContext(localClickPos, target, out var ctx))
            return false;

        var attempt = _pickupCoordinator.TryDroppedWeapon(ctx);
        if (!ApplyPickupAttempt(attempt))
            return false;

        if (target.EntityId is { } id && _droppedWeaponTextures.TryGetValue(id, out var tex))
        {
            tex?.Dispose();
            _droppedWeaponTextures.Remove(id);
        }

        return true;
    }

    private bool ExecuteResourceChunkPickup(int index, Vector2 localClickPos)
    {
        if (!TryBuildPickupContext(localClickPos, PickupClickTargetKind.ResourceChunk, index, out var ctx))
            return false;

        var attempt = _pickupCoordinator.TryResourceChunk(ctx);
        return ApplyPickupAttempt(attempt);
    }

    private bool ExecutePlacedBodyPartPickup(int index, Vector2 localClickPos)
    {
        var digState = _sessionController.CurrentDigState;
        if (digState is null || index < 0 || index >= digState.PlacedObjects.Count)
            return false;

        var limb = digState.PlacedObjects[index];
        if (!limb.IsActive || !limb.Category.HasFlag(PlacedObjectCategory.BodyPart))
            return false;

        if (!TryBuildPickupContext(localClickPos, PickupClickTargetKind.PlacedBodyPart, index, out _))
            return false;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return false;

        var held = WorldItemPickupService.FromPlacedBodyPart(limb);
        var limbResult = _worldItemPickup.TryPickupHeldBodyPart(character, held);
        SpawnMsg(limbResult.Message);
        if (!limbResult.Success)
            return false;

        digState.PlacedObjects.RemoveAt(index);
        return true;
    }

    private bool ExecuteSceneDroppedLimbPickup(int index, Vector2 localClickPos)
    {
        if (index < 0 || index >= _droppedLimbs.Count)
            return false;

        if (!TryBuildPickupContext(localClickPos, PickupClickTargetKind.SceneDroppedLimb, index, out _))
            return false;

        var limb = _droppedLimbs[index];
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return false;

        var held = new HeldBodyPart
        {
            ObjectId = EntityId.New(),
            DisplayName = $"Severed {limb.PartType}",
            SpeciesId = "unknown",
            PrimaryMaterialId = new DefinitionId("unknown"),
            PartType = limb.PartType,
            PickupMassKg = limb.Mass,
            Width = 0.1,
            Height = 0.15,
            Depth = 0.05
        };
        var limbResult = _worldItemPickup.TryPickupHeldBodyPart(character, held);
        SpawnMsg(limbResult.Message);
        if (!limbResult.Success)
            return false;

        _droppedLimbs.RemoveAt(index);
        return true;
    }

    private bool ExecutePlacedItemPickup(int index, Vector2 localClickPos)
    {
        if (!TryBuildPickupContext(localClickPos, PickupClickTargetKind.PlacedItem, index, out var ctx))
            return false;

        var attempt = _pickupCoordinator.TryPlacedItem(ctx);
        if (!attempt.Handled)
            return false;

        if (attempt.Message.Length > 0)
            SpawnMsg(attempt.Message);

        if (!attempt.Success && attempt.Message == PickupResult.InvalidItem.Message)
            return true;

        return attempt.Success;
    }

    // â”€â”€ Helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private bool TryBuildPickupContext(
        Vector2 localClickPos,
        PickupClickTarget target,
        out PickupTileContext context) =>
        TryBuildPickupContext(localClickPos, target.Kind, target.ListIndex, out context, target);

    private bool TryBuildPickupContext(
        Vector2 localClickPos,
        PickupClickTargetKind kind,
        int listIndex,
        out PickupTileContext context,
        PickupClickTarget? fullTarget = null)
    {
        context = null!;
        if (!PickupClickResolver.TryResolveDepth(_sessionController, out var depthLevel, out var dungeonIndex))
            return false;

        var world = _sessionController.World;
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;

        context = new PickupTileContext
        {
            LocalClickX = localClickPos.X,
            LocalClickY = localClickPos.Y,
            DepthLevel = depthLevel,
            DungeonIndex = dungeonIndex,
            SegX = seg.SegX,
            SegY = seg.SegY,
            SegSize = segSize,
            CharacterService = _characterService,
            ItemPickup = _worldItemPickup,
            MonsterService = _monsterService,
            DigState = _sessionController.CurrentDigState,
            TileSize = _getTileSize(),
            CreatureSpriteScale = _getCreatureSpriteScale(),
            Filter = fullTarget is not null
                ? PickupEntityFilter.FromTarget(fullTarget.Value)
                : PickupEntityFilter.FromTarget(new PickupClickTarget(kind, listIndex))
        };
        return true;
    }

    private bool ApplyPickupAttempt(WorldPickupAttempt attempt, bool multiLine = false)
    {
        if (!attempt.Handled)
            return false;

        if (attempt.Message.Length > 0)
        {
            if (multiLine && attempt.Message.Contains('\n'))
            {
                var lines = attempt.Message.Split('\n');
                for (var i = 0; i < lines.Length; i++)
                    SpawnMsgOffset(lines[i], i);
            }
            else
            {
                SpawnMsg(attempt.Message);
            }
        }

        return attempt.Success;
    }

    private void SpawnMsg(string msg) =>
        _floatingTextMgr.Spawn(msg,
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.35f), lifetime: 1.2f);

    private void SpawnMsgOffset(string msg, int lineIndex) =>
        _floatingTextMgr.Spawn(msg,
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.35f - lineIndex * 20f), lifetime: 1.2f);
}

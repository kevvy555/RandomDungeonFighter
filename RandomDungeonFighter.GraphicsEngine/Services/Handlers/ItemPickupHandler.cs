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
using PlacedLocationContext = RandomDungeonFighter.CoreGameEngine.World.PlacedObjects.PlacedLocationContext;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Rendering.Items;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services.World.Pickup;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.GraphicsEngine.Services.Models;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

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
    private readonly Func<ItemVisualCacheService?>? _getItemVisualCache;
    private readonly WorldDropService? _worldDropService;
    private readonly Func<float> _getTileSize;
    private readonly Func<float> _getCreatureSpriteScale;
    private readonly Func<Texture2D?> _getPx;
    private readonly Func<SpriteFont?> _getFont;
    private readonly FloorDropRenderer _floorDropRenderer;
    private ItemPartInspectOverlay? _itemPartInspectOverlay;
    private PickupChoiceCoordinator? _pickupChoiceCoordinator;

    internal FloorDropRenderer FloorRenderer => _floorDropRenderer;

    internal void SetItemPartInspectOverlay(ItemPartInspectOverlay overlay) =>
        _itemPartInspectOverlay = overlay ?? throw new ArgumentNullException(nameof(overlay));

    internal void InitializePickupChoice(MultiItemPickupPopup popup) =>
        _pickupChoiceCoordinator = new PickupChoiceCoordinator(popup, SpawnMsg);

    internal void UpdatePickupChoiceFocus() => _pickupChoiceCoordinator?.UpdateFocus();

    public ItemPickupHandler(
        GameSessionController sessionController,
        CharacterService characterService,
        WorldItemPickupService worldItemPickup,
        WorldPickupCoordinator? pickupCoordinator,
        IDefinitionStore? definitionStore,
        MonsterService? monsterService,
        FloatingTextManager floatingTextMgr,
        List<DroppedPart> droppedParts,
        List<DroppedLimb> droppedLimbs,
        Func<ItemVisualCacheService?>? getItemVisualCache,
        WorldDropService? worldDropService,
        Func<float> getTileSize,
        Func<float> getCreatureSpriteScale,
        Func<Texture2D?> getPx,
        Func<SpriteFont?> getFont,
        Func<DefinitionId, Texture2D?>? getMaterialTexture = null,
        Func<string, Texture2D?>? tryLoadTexture = null)
    {
        _sessionController = sessionController;
        _characterService = characterService;
        _worldItemPickup = worldItemPickup ?? throw new ArgumentNullException(nameof(worldItemPickup));
        _pickupCoordinator = pickupCoordinator ?? CreatePickupCoordinator();
        _definitionStore = definitionStore;
        _monsterService = monsterService;
        _floatingTextMgr = floatingTextMgr;
        _droppedParts = droppedParts;
        _droppedLimbs = droppedLimbs;
        _getItemVisualCache = getItemVisualCache;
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
            getItemVisualCache,
            getTileSize,
            getCreatureSpriteScale,
            getPx,
            getFont,
            getMaterialTexture,
            resolveItem: id => characterService.ItemStorage.GetItem(id),
            tryLoadTexture: tryLoadTexture);
    }

    public void DrawDroppedParts(SpriteBatch sb, Vector2 origin, long segX, long segY, int segSize, int depthLevel, int dungeonIndex) =>
        _floorDropRenderer.DrawDroppedParts(sb, origin, segX, segY, segSize, depthLevel, dungeonIndex);

    public void DrawFloorChunks(SpriteBatch sb, Vector2 origin) =>
        _floorDropRenderer.DrawFloorChunks(sb, origin);

    public void DrawDroppedWeapons(SpriteBatch sb, Vector2 origin, int depthLevel, long segX, long segY, int segSize,
        Func<string, Texture2D?> tryLoadTexture, SamplerState resumeSampler) =>
        _floorDropRenderer.DrawDroppedWeapons(sb, origin, depthLevel, segX, segY, segSize, tryLoadTexture, resumeSampler);

    public void DrawDroppedLimbs(SpriteBatch sb, Vector2 origin, long segX, long segY, int segSize, int depthLevel) =>
        _floorDropRenderer.DrawDroppedLimbs(sb, origin, segX, segY, segSize, depthLevel);

    public void DrawPlacedObjects(SpriteBatch sb, Vector2 origin, int depthLevel, int dungeonIndex, long segX, long segY, int segSize,
        SamplerState resumeSampler) =>
        _floorDropRenderer.DrawPlacedObjects(sb, origin, depthLevel, dungeonIndex, segX, segY, segSize, resumeSampler);

    // -- Pickup interaction (click bounds + topmost draw order) -----------------

    /// <summary>
    /// Shows the shared inspect overlay for the topmost floor target at <paramref name="localClickPos"/>.
    /// Does not pick up the object.
    /// </summary>
    public bool TryInspectAtClick(Vector2 localClickPos)
    {
        if (_itemPartInspectOverlay is null)
            return false;

        var target = PickupClickResolver.Resolve(
            localClickPos.X,
            localClickPos.Y,
            _sessionController,
            _monsterService,
            _definitionStore,
            _getTileSize(),
            _getCreatureSpriteScale(),
            resolveItem: id => _characterService.ItemStorage.GetItem(id));

        if (target is null)
            return false;

        if (!FloorInspectFormatter.TryBuildSections(
                target.Value,
                _sessionController.CurrentDigState,
                _monsterService,
                _characterService,
                _definitionStore,
                out var sections,
                out var title))
            return false;

        _itemPartInspectOverlay.Show(sections, title);
        return true;
    }

    /// <summary>
    /// Picks up the topmost floor object whose drawable bounds contain <paramref name="localClickPos"/>.
    /// </summary>
    public bool TryPickupAtClick(Vector2 localClickPos, Point screenPosition)
    {
        var target = PickupClickResolver.Resolve(
            localClickPos.X,
            localClickPos.Y,
            _sessionController,
            _monsterService,
            _definitionStore,
            _getTileSize(),
            _getCreatureSpriteScale(),
            resolveItem: id => _characterService.ItemStorage.GetItem(id));

        if (target is null)
        {
            if (PickupClickResolver.IsCorpseClickOutOfLootRange(
                    localClickPos.X,
                    localClickPos.Y,
                    _sessionController,
                    _monsterService,
                    _getTileSize(),
                    _getCreatureSpriteScale()))
            {
                SpawnMsg("Too far to loot.");
                return true;
            }

            return false;
        }

        if (target.Value.Kind == PickupClickTargetKind.Corpse)
        {
            if (_pickupChoiceCoordinator is null)
            {
                SpawnMsg("Loot menu unavailable.");
                return true;
            }

            var player = _sessionController.World.Player;
            var seg = player.Position.Segment;
            var segSize = _sessionController.Session.Config.SegmentSizeTiles;
            var choiceCtx = new PickupChoiceContext
            {
                Character = _characterService.GetCurrentCharacter(),
                CharacterService = _characterService,
                ItemPickup = _worldItemPickup,
                MonsterService = _monsterService,
                CorpseListIndex = target.Value.ListIndex,
                PlayerLocalX = player.X,
                PlayerLocalY = player.Y,
                PlayerSegmentX = seg.SegX,
                PlayerSegmentY = seg.SegY,
                SegmentSizeTiles = segSize
            };
            return _pickupChoiceCoordinator.TryHandleClick(
                target.Value,
                choiceCtx,
                new Vector2(screenPosition.X, screenPosition.Y));
        }

        if (!TryBuildPickupContext(localClickPos, target.Value, out var ctx))
            return false;

        var attempt = _pickupCoordinator.TryPickupAt(ctx);
        if (attempt.Success && attempt.PickedItemId is { } pickedId)
            DisposeDroppedWeaponTexture(pickedId);

        return ApplyPickupAttempt(attempt, target.Value.Kind);
    }

    private WorldPickupCoordinator CreatePickupCoordinator() =>
        new(new KeyValuePair<PickupClickTargetKind, IWorldPickupTarget>[]
        {
            new(PickupClickTargetKind.Corpse, new CorpseLootPickupTarget()),
            new(PickupClickTargetKind.ResourceChunk, new ResourceChunkPickupTarget()),
            new(PickupClickTargetKind.PlacedBodyPart, new PlacedBodyPartPickupTarget(
                _characterService, _worldItemPickup)),
            new(PickupClickTargetKind.PlacedItem, new PlacedItemPickupTarget())
        });

    private void DisposeDroppedWeaponTexture(EntityId itemId) =>
        _getItemVisualCache?.Invoke()?.RemoveEntity(itemId);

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
            ActiveLocation = _sessionController.IsSurfaceMode
                ? PlacedLocationContext.Surface
                : PlacedLocationContext.Dungeon,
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

    private bool ApplyPickupAttempt(WorldPickupAttempt attempt, PickupClickTargetKind kind) =>
        EvaluatePickupAttemptResult(attempt, kind, SpawnMsg, SpawnMsgOffset);

    internal static bool EvaluatePickupAttemptResult(
        WorldPickupAttempt attempt,
        PickupClickTargetKind kind,
        Action<string>? showMessage = null,
        Action<string, int>? showMessageOffset = null)
    {
        if (!attempt.Handled)
            return false;

        if (attempt.Message.Length > 0)
        {
            var multiLine = kind == PickupClickTargetKind.Corpse && attempt.Message.Contains('\n');
            if (multiLine)
            {
                var lines = attempt.Message.Split('\n');
                for (var i = 0; i < lines.Length; i++)
                    showMessageOffset?.Invoke(lines[i], i);
            }
            else
            {
                showMessage?.Invoke(attempt.Message);
            }
        }

        if (!attempt.Success && kind == PickupClickTargetKind.PlacedItem
            && attempt.Message == PickupResult.InvalidItem.Message)
            return true;

        return attempt.Success;
    }

    private void SpawnMsg(string msg) =>
        _floatingTextMgr.Spawn(msg,
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.35f), lifetime: 1.2f);

    private void SpawnMsgOffset(string msg, int lineIndex) =>
        _floatingTextMgr.Spawn(msg,
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.35f - lineIndex * 20f), lifetime: 1.2f);
}

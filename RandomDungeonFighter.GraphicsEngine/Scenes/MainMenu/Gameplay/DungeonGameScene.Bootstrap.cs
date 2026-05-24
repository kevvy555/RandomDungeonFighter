using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.Sprites;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Processing;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Swing;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RandomDungeonFighter.GraphicsEngine.Services.Models;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

public sealed partial class DungeonGameScene
{
    // -----------------------------------------------------------------------
    //  Collision sync
    // -----------------------------------------------------------------------

    /// <summary>
    /// Sets <see cref="WorldEntity.CollisionHalfWidth"/> / <see cref="WorldEntity.CollisionHalfDepth"/>
    /// from the current character torso; falls back to <see cref="PlayerCollisionRadiusTiles"/>.
    /// </summary>
    private void SyncPlayerCollisionFromCharacter()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is { BodyParts.Count: > 0 })
            TorsoCollisionBounds.ApplyToEntityFromBodyParts(
                _world.Player, character.BodyParts, PlayerCollisionRadiusTiles, _creatureSpriteScale);
        else
            _sessionController.SetCollisionRadius(PlayerCollisionRadiusTiles);
    }

    // -----------------------------------------------------------------------
    //  Nez lifecycle
    // -----------------------------------------------------------------------

    public override void Initialize()
    {
        base.Initialize();

        ClearColor = Color.Black;
        AddRenderer(new DungeonRenderer(this));
        AddRenderer(new ScreenSpaceRenderer(1, HudRenderLayer, ParticleRenderLayer));

        var bleedCamEntity = CreateEntity("creature-bleed-screen-cam");
        _creatureBleedScreenCamera = bleedCamEntity.AddComponent<Camera>();
    }

    public override void OnStart()
    {
        base.OnStart();
        InitializeMenuScene();

        // Initialise sound system
        try
        {
            _soundService = new SoundService();
            _soundService.LoadContent();

            // Apply persisted audio settings
            if (_audioSettings is not null)
            {
                _soundService.SetMasterVolume(_audioSettings.MasterVolume);
                _soundService.SetEffectsVolume(_audioSettings.EffectsVolume);
                _soundService.SetMuted(_audioSettings.AudioMuted);
            }
        }
        catch (Exception ex)
        {
            DebugLog.Log($"[SOUND] Init failed: {ex.Message}", DebugLogSeverity.Warning);
            _soundService = null;
        }

        SpriteAtlas? forgeAtlas = null;
        try
        {
            forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
        }
        catch (Exception ex)
        {
            Nez.Debug.Error($"Failed to load ForgeAtlas: {ex.Message}");
        }

        LabelStyle fontSmallStyle;
        LabelStyle fontMedStyle;
        try
        {
            var font22 = Content.LoadBitmapFont("Content/Fonts/CormorantRegular_22.fnt");
            var font28 = Content.LoadBitmapFont("Content/Fonts/CormorantRegular_28.fnt");
            fontSmallStyle = font22 != null ? new LabelStyle { Font = font22 } : new LabelStyle();
            fontMedStyle = font28 != null ? new LabelStyle { Font = font28 } : new LabelStyle();
        }
        catch (Exception ex)
        {
            Nez.Debug.Error($"Error loading fonts: {ex.Message}");
            fontSmallStyle = new LabelStyle();
            fontMedStyle = new LabelStyle();
        }

        _inventoryController = new DungeonInventoryController(
            _characterService,
            _sessionController,
            _monsterService,
            _drops,
            getPickupHandler: () => _pickupHandler,
            _definitionStore,
            _combatPipeline,
            getWorldDropProvider: () => _worldDropProvider);

        _hud = new DungeonHudController(
            _characterService,
            _sessionController,
            _definitionStore,
            _derivedStatsService,
            _combatPipeline?.SpeciesDefinitionService,
            _combatPipeline?.CombatService,
            _combatPipeline?.InjuryEffectService,
            _combatPipeline?.InjuryEffectDefinitionService,
            _renderState,
            _floatingTextMgr,
            _enteredDungeonIndices,
            _backToDungeonGen,
            getTileSize: () => _rendering.TileSize,
            getPlayerLayer: () => _rendering.GetPlayerLayer(),
            getDebugLayerInfo: () => _rendering.GetDebugLayerInfo(),
            getDebugZOffset: () => _rendering.DebugZOffset,
            syncWorld: SyncWorld,
            tryLoadTexture: TryLoadTexture,
            getPickedUpLimbs: () => HeldBodyPartDisplayMapper.ToDroppedLimbs(
                _characterService.GetHeldBodyPartsForCurrentCharacter()),
            getWornInventoryItems: _inventoryController.GetWornInventoryItems,
            dropInventoryItem: _inventoryController.DropInventoryItemAsync,
            dropInventoryMaterial: _inventoryController.DropInventoryMaterialAsync,
            dropInventoryBodyPart: _inventoryController.DropInventoryBodyPartAsync,
            equipInventoryItem: _inventoryController.EquipInventoryItemAsync,
            unequipInventoryItem: _inventoryController.UnequipInventoryItemAsync,
            isInventoryItemEquipped: _inventoryController.IsInventoryItemEquipped);

        _interaction = new DungeonInteractionController(
            _sessionController,
            isMouseOverHud: _hud.IsMouseOverHud,
            getCameraPx: () => _rendering.CameraPx,
            getTileSize: () => _rendering.TileSize,
            getHoverTile: () => _rendering.HoverTile,
            setSurfaceInfoDungeonIndex: v => _hud.SurfaceInfoDungeonIndex = v,
            isMiningSwingSelected: () => PlayerSwingCatalog.IsMiningKind(_attack.SelectedSwing),
            tryBeginPlayerCombatSwing: (attackWallTile, ug) => _combatController.TryBeginPlayerCombatSwing(attackWallTile, ug),
            hasPickupTargets: () =>
                (_monsterService is not null && _monsterService.DeadMonsters.Count > 0)
                || (_sessionController.CurrentDigState?.ResourceChunks.Count > 0)
                || (_sessionController.CurrentDigState?.PlacedObjects.Count > 0));

        _combatPresentation = new DungeonCombatPresentationController(
            _characterService,
            _soundService,
            _floatingTextMgr,
            _severedLimbMgr,
            getTileSize: () => _rendering.TileSize,
            getCreatureSpriteScale: () => _creatureSpriteScale,
            getCameraPx: () => _rendering.CameraPx,
            applyPlayerKnockback: (dx, dy) =>
            {
                var newPx = _world.Player.X + dx;
                var newPy = _world.Player.Y + dy;
                if (_world.IsWalkable(newPx, newPy))
                {
                    _world.Player.X = newPx;
                    _world.Player.Y = newPy;
                }
            },
            setLastPlayerCombatOutcome: outcome => _hud.LastPlayerCombatOutcome = outcome);

        _monsters = new DungeonMonsterController(
            _monsterService,
            _sessionController,
            _characterService,
            _definitionStore,
            _soundService,
            getWorld: () => _sessionController.World,
            getActiveDungeonIndex: () => _activeDungeonIndex,
            onDungeonActivating: (newIdx, scenario) =>
            {
                _activeDungeonIndex = newIdx;
                scenario?.Objective.Activate();
                if (!_enteredDungeonIndices.Contains(newIdx))
                    _enteredDungeonIndices.Add(newIdx);
            },
            applyMonsterAttacks: (attackers, ctx) => _combatController.ApplyMonsterAttacksToPlayer(attackers, ctx),
            processMonsterMeleeRunners: (ctx, onDeath) => _combatController.ProcessMonsterMeleeRunners(ctx, onDeath),
            tickPlayerBleed: (dt, absX, absY, depth, dungeonIdx) => _effects.TickPlayerBleed(dt, absX, absY, depth, dungeonIdx),
            ensureMonsterSpriteLoaded: m => _monsterRenderer?.EnsureSpeciesLoaded(m.SpeciesId, m.SpritePrefix, m.DeadSpritePath, TryLoadTexture),
            updateMonsterRenderer: dt => _monsterRenderer?.Update(dt, _monsterService?.Monsters),
            isArenaMode: () => IsArenaMode,
            arenaInterceptDeath: () => ArenaInterceptDeath());

        _effects = new CreatureConditionEffectsController(
            _characterService,
            _monsterService,
            _sessionController,
            _world,
            getTileSize: () => _rendering.TileSize,
            createEntity: name => CreateEntity(name),
            arenaInterceptDeath: () => ArenaInterceptDeath(),
            navigateToGameOver: () => { Core.Scene = new GameOverScene(_backToDungeonGen); },
            particleRenderLayer: ParticleRenderLayer);

        _rendering = new DungeonRenderCoordinator(
            _sessionController,
            _hud,
            _renderState,
            _characterService,
            _floatingTextMgr,
            _severedLimbMgr,
            tickCreatureDrips: (dt, origin) => _effects.TickCreatureDrips(dt, origin),
            consumeHitBursts: origin => _effects.ConsumeHitBursts(origin),
            getSwingHudLabel: () => PlayerSwingCatalog.GetHudLabel(_attack.SelectedSwing),
            getIsArenaMode: () => IsArenaMode);

        _inputController = new DungeonInputController(
            _input,
            _hud,
            _renderState,
            _sessionController,
            _rendering,
            _characterService,
            onOpenCrafting: _onOpenCrafting,
            onOpenSaveGame: _onOpenSaveGame,
            monsterService: _monsterService,
            syncWorld: SyncWorld,
            cyclePlayerSwing: popupOpen => _combatController.CyclePlayerSwingForward(popupOpen));

        _combatController = new DungeonMeleeCombatController(
            _characterService,
            _sessionController,
            _rendering,
            _attack,
            _creatureMeleeCombat,
            _combatPresentation,
            _soundService,
            _monsterService,
            _monsters,
            _floatingTextMgr,
            _gripAssessmentService,
            _renderState,
            _hud,
            _combatPipeline,
            getWorld: () => _world,
            tryAttackHoveredDoor: d => _doorHandler?.TryAttackHoveredDoor(d) ?? false);

        if (_combatPipeline is not null)
            _combatPipeline.CombatService.CombatResolved += _combatController.OnCombatResolved;
        if (_monsterRenderer is not null)
            _monsterRenderer.OnMonsterAnimationEvent += _combatController.HandleMonsterAnimationEvent;

        var hudUi = CreateMenuUi(forgeAtlas!, fontIndex: 0, renderLayer: HudRenderLayer, backgroundTexturePath: "");
        _hud.SetupHudUi(hudUi.Stage, hudUi.Skin, hudUi.ButtonStyle, forgeAtlas, fontSmallStyle, fontMedStyle, IsArenaMode);
        ArenaOnStart();
        SyncPlayerCollisionFromCharacter();
    }

    public override void Unload()
    {
        FlushWorldRuntimeToDigState();
        GameSessionStore.ClearPreSaveCapture();
        UnsubscribeSpatialEvents();
        if (_combatPipeline is not null)
            _combatPipeline.CombatService.CombatResolved -= _combatController.OnCombatResolved;
        if (_monsterRenderer is not null)
            _monsterRenderer.OnMonsterAnimationEvent -= _combatController.HandleMonsterAnimationEvent;
        base.Unload();
    }

    // -----------------------------------------------------------------------
    //  Render entry point (called by DungeonRenderer)
    // -----------------------------------------------------------------------

    internal void RenderDungeon(SpriteBatch sb)
    {
        EnsureLoadedContent();
        _rendering.Render(sb);
    }

    // -----------------------------------------------------------------------
    //  Content loading
    // -----------------------------------------------------------------------

    private void EnsureLoadedContent()
    {
        if (_contentLoaded)
            return;

        var device = Core.GraphicsDevice;
        if (device is null)
            return;

        InitCoreResources(device);
        InitInteractionHandlers();
        InitTextures();
        InitCharacterRenderer();
        InitMonsterRenderer();
        InitSeveredLimbSystem();
        InitTileSystem(device);

        _contentLoaded = true;
    }

    private void InitCoreResources(GraphicsDevice device)
    {
        if (_rendering.Px is null)
        {
            _rendering.Px = new Texture2D(device, 1, 1);
            _rendering.Px.SetData([Color.White]);
        }

        _rendering.Font ??= Core.Content.Load<SpriteFont>("Fonts/DefaultFont");
        _floatingTextMgr.Font ??= _rendering.Font;
        _playerLimbRenderer?.SetDebugFont(_rendering.Font);

        if (_spaceRenderer is null && _rendering.Px is not null)
        {
            _spaceRenderer = new SpaceRenderer(_rendering.Px, _rendering.WallTex, _rendering.TileSize, _rendering.Font, _sessionController, _world);
            _rendering.SpaceRenderer = _spaceRenderer;
        }

        if (_debugOverlay is null && _rendering.Px is not null)
        {
            _debugOverlay = new DebugOverlayRenderer(
                _rendering.Px, _rendering.Font, () => _rendering.TileSize, _sessionController, () => _world,
                _monsterService, _creatureMeleeCombat, _materialColors,
                (door, origin, segOffX, segOffY) =>
                    _doorHandler?.GetDoorHingeScreen(door, origin, segOffX, segOffY, _rendering.TileSize)
                    ?? Vector2.Zero,
                _monsterRenderer);
            _rendering.DebugOverlay = _debugOverlay;
        }
    }

    private void InitInteractionHandlers()
    {
        if (_definitionStore is not null)
            _drops.EnsureItemVisualCache(_definitionStore, TryLoadTexture);

        _miningHandler ??= new MiningSwingHandler(
            _miningYield, _combatDamage, _gripAssessmentService, _combatOrchestrator,
            _definitionStore, _characterService, _sessionController,
            _floatingTextMgr, _attack.SwingAnim, _drops.DroppedParts, _soundService,
            getDropService: () => _worldDropProvider?.GetOrCreate(),
            getPlayerDropContext: () =>
            {
                var segSize = _sessionController.Session.Config.SegmentSizeTiles;
                var playerSeg = _sessionController.World.Player.Position.Segment;
                var absX = (float)(playerSeg.SegX * segSize + _sessionController.World.Player.X);
                var absY = (float)(playerSeg.SegY * segSize + _sessionController.World.Player.Y);
                var playerAbsZ = (long)Math.Round(_sessionController.ZSlice * segSize);
                var depth = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(playerAbsZ) ?? 0;
                var dungeonIndex = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelInfo(playerAbsZ)?.DungeonIndex ?? 0;
                var location = _worldDropProvider?.ResolveDropLocationContext()
                    ?? (_sessionController.IsSurfaceMode ? PlacedLocationContext.Surface : PlacedLocationContext.Dungeon);
                return new DropActorContext(absX, absY, depth, dungeonIndex, "player", location, playerAbsZ);
            },
            isMouseOverHud: _hud.IsMouseOverHud,
            getSelectedSwing: () => _attack.SelectedSwing,
            onMiningLimbSwingVisual: (factor, attackId) => _combatController.PlayMiningLimbSwingVisual(factor, attackId),
            onMiningLimbSwingStarted: attackId => _combatController.PlayMiningLimbSwingStrike(attackId),
            invalidateWeaponCache: () => { _tileRenderer?.InvalidateWeaponCache(); _combatController.RecalculatePlayerGrip(); },
            tryGetWeaponGripWorldTiles: (character, playerAbsX, playerAbsY, segOffsetX, segOffsetY, facingRadians) =>
            {
                if (_tileRenderer is null)
                    return (false, playerAbsX, playerAbsY);
                var ok = _tileRenderer.TryGetPlayerWeaponGripWorldTiles(
                    character,
                    playerAbsX,
                    playerAbsY,
                    segOffsetX,
                    segOffsetY,
                    facingRadians,
                    _rendering.TileSize,
                    _rendering.CameraPx,
                    out var gx,
                    out var gy);
                return ok ? (true, gx, gy) : (false, playerAbsX, playerAbsY);
            });
        _interaction.MiningHandler = _miningHandler;
        _rendering.MiningHandler = _miningHandler;
        _inputController.MiningHandler = _miningHandler;
        _combatController.MiningHandler = _miningHandler;

        _doorHandler ??= new DoorInteractionHandler(
            _sessionController, _characterService, _definitionStore,
            _floatingTextMgr, _miningHandler, _soundService,
            getTileSize: () => _rendering.TileSize,
            getCameraPx: () => _rendering.CameraPx,
            getUseGameGraphics: () => _renderState.Environment == ComponentRenderMode.FullGraphics,
            getPx: () => _rendering.Px,
            getDoorTex: () => _doorTex);
        _interaction.DoorHandler = _doorHandler;

        var worldItemPickup = new WorldItemPickupService(
            _characterService,
            _definitionStore,
            speciesId =>
            {
                var store = _combatPipeline?.SpeciesStore;
                return store is not null && store.HasSpecies(speciesId)
                    ? store.GetSpecies(speciesId)
                    : null;
            });
        _pickupHandler ??= new ItemPickupHandler(
            _sessionController, _characterService, worldItemPickup, pickupCoordinator: null, _definitionStore,
            _monsterService, _floatingTextMgr,
            _drops.DroppedParts, _drops.DroppedLimbs, () => _drops.ItemVisualCache,
            _drops.WorldDropService,
            getTileSize: () => _rendering.TileSize,
            getCreatureSpriteScale: () => _creatureSpriteScale,
            getPx: () => _rendering.Px,
            getFont: () => _rendering.Font,
            getMaterialTexture: matId => _dungeonTextures?.GetMaterialTexture(matId),
            tryLoadTexture: TryLoadTexture);
        if (_hud.ItemPartInspectOverlay is not null)
            _pickupHandler.SetItemPartInspectOverlay(_hud.ItemPartInspectOverlay);
        _hud.WirePickupChoiceHandler(_pickupHandler);
        _interaction.PickupHandler = _pickupHandler;
        _hud.SetItemVisualCache(_drops.ItemVisualCache);
    }

    private void InitTextures()
    {
        _rendering.FloorTex ??= TryLoadTexture("Images/Tiles/Tiles")
                     ?? TryLoadTexture("Images/Tiles/Rock");
        _rendering.WallTex ??= TryLoadTexture("Images/Tiles/Rock");
        _rendering.BrokenRockStages[0] ??= TryLoadTexture("Images/Tiles/BrokenRock1");
        _rendering.BrokenRockStages[1] ??= TryLoadTexture("Images/Tiles/BrokenRock2");
        _rendering.BrokenRockStages[2] ??= TryLoadTexture("Images/Tiles/BrokenRock3");
        _rendering.BrokenRockStages[3] ??= TryLoadTexture("Images/Tiles/BrokenRock4");
        _doorTex ??= TryLoadTexture("Images/Tiles/DoorTop");
        _doorOpenTex ??= TryLoadTexture("Images/Tiles/DoorTopRight");
        _playerTex ??= GetPlayerTexture();
        _rendering.GrassTex ??= TryLoadTexture("Images/Tiles/Grass");
        _rendering.SnowTex ??= TryLoadTexture("Images/Tiles/tile_snow");
        _rendering.StairsTex ??= TryLoadTexture("Images/Tiles/Stairs");
        _rendering.StairsEntranceTex ??= TryLoadTexture("Images/Tiles/StairsEntrance");

        if (!_rendering.TileVariantsLoadAttempted)
        {
            _rendering.TileVariantsLoadAttempted = true;
            _rendering.TileVariants[0] = TryLoadTexture("Images/Tiles/RepeatingTiles/A_digital_pixel_art_top-down_seamless_texture_show");
            _rendering.TileVariants[1] = TryLoadTexture("Images/Tiles/RepeatingTiles/A_pixel_art_top-down_dungeon_floor_tile_depicts_an");
            _rendering.TileVariants[2] = TryLoadTexture("Images/Tiles/RepeatingTiles/A_pixel_art_top-down_dungeon_floor_tile_features_w");
            _rendering.TileVariants[3] = TryLoadTexture("Images/Tiles/RepeatingTiles/A_pixel_art_top-down_seamless_dungeon_floor_tile_f");
            _rendering.TileVariants[4] = TryLoadTexture("Images/Tiles/RepeatingTiles/A_pixel_art_top-down_seamless_texture_of_stone_dun");
            _rendering.TileVariants[5] = TryLoadTexture("Images/Tiles/Stairs");
        }
    }

    private void InitCharacterRenderer()
    {
        if (_bodyRenderer is null)
        {
            _bodyRenderer = new Rendering.CharacterBodyRenderer();
            _bodyRenderer.TryLoad(TryLoadTexture);
        }

        if (_playerLimbRenderer is not null || _rendering.Px is null)
            return;

        _playerLimbRenderer = new Rendering.CreatureLimbRenderer(_rendering.Px);
        _inputController.PlayerLimbRenderer = _playerLimbRenderer;
        _combatController.PlayerLimbRenderer = _playerLimbRenderer;
        _playerLimbRenderer.LimbInspectorState = _hud.LimbInspectorRuntime;
        _playerLimbRenderer.JointConstraints = JointConstraint.HumanoidDefaults;
        var character = _characterService.GetCurrentCharacter();
        if (character is not null)
        {
            var speciesId = string.IsNullOrEmpty(character.SpeciesId) ? "generic" : character.SpeciesId;
            _playerLimbRenderer.LoadSpeciesTextures(speciesId, TryLoadTexture);

            if (character.BodyParts.Count > 0)
            {
                _playerLimbRenderer.InitializeAnimation(character.BodyParts);
                _combatController.RecalculatePlayerGrip();
            }
        }

        _playerLimbRenderer.OnAnimationEvent += _combatController.HandlePlayerAnimationEvent;
        _playerLimbRenderer.SetDebugFont(_rendering.Font);

        if (_ellipseClipEffect is null)
        {
            try
            {
                _ellipseClipEffect = Core.Content.Load<Effect>("Effects/EllipseClip");
            }
            catch (Microsoft.Xna.Framework.Content.ContentLoadException ex)
            {
                DebugLog.Log($"Failed to load EllipseClip effect: {ex.Message}", DebugLogSeverity.Warning);
            }
        }

        if (_ellipseClipEffect is not null)
            _playerLimbRenderer.SetEllipseClipEffect(_ellipseClipEffect);
    }

    private void InitMonsterRenderer()
    {
        if (_monsterRenderer is null || _rendering.Px is null)
            return;

        _monsterRenderer.Init(_rendering.Px, _definitionStore, _monsterService?.ItemStorage, _rendering.Font);
        if (_ellipseClipEffect is not null)
            _monsterRenderer.SetEllipseClipEffect(_ellipseClipEffect);
        if (_monsterService is not null)
        {
            foreach (var m in _monsterService.Monsters)
                _monsterRenderer.EnsureSpeciesLoaded(m.SpeciesId, m.SpritePrefix, m.DeadSpritePath, TryLoadTexture);
        }
    }

    private void InitSeveredLimbSystem()
    {
        _severedLimbMgr.Init(_rendering.Px);
        _severedLimbMgr.LoadTextures(TryLoadTexture);
        if (_monsterService is not null)
        {
            foreach (var m in _monsterService.Monsters)
                _severedLimbMgr.LoadTextures(TryLoadTexture, m.SpeciesId);
        }
        _effects.Init(_rendering.Px);

        _severedLimbMgr.SetTextureLoader(TryLoadTexture);
        _severedLimbMgr.ResolveLandingNear = (x, y, depth, dungeon) =>
            Services.World.BallisticDropLandingResolver.SnapWorldNear(
                _sessionController, x, y, depth, dungeon,
                Services.World.BallisticDropLandingResolver.SeveredLimbScatterRadiusTiles);

        _effects.RegisterLimbDrainOnLanded(
            _severedLimbMgr,
            ParticleRenderLayer,
            onLimbLandedDropPart: (partType, mass, worldX, worldY, depthLevel, dungeonIndex, speciesId, primaryMaterialId) =>
            {
                var dropService = _worldDropProvider?.GetOrCreate();
                if (dropService is null)
                    return null;

                var species = string.IsNullOrWhiteSpace(speciesId) ? "unknown" : speciesId;
                var material = string.IsNullOrWhiteSpace(primaryMaterialId)
                    ? new DefinitionId("unknown")
                    : new DefinitionId(primaryMaterialId);
                var location = _worldDropProvider!.ResolveDropLocationContext();
                var segSize = _sessionController.Session.Config.SegmentSizeTiles;
                var playerAbsZ = (long)Math.Round(_sessionController.ZSlice * segSize);
                return dropService.DropBodyPart(
                    partType,
                    mass,
                    new DefinitionId(species),
                    material,
                    new DropActorContext(worldX, worldY, depthLevel, dungeonIndex, species, location, playerAbsZ),
                    DropPlacementMode.BallisticLanding);
            },
            getRenderOrigin: () => _rendering.LastRenderOrigin);
    }

    private void InitTileSystem(GraphicsDevice device)
    {
        _contour ??= new ContourRenderer(device);

        if (_dungeonTextures is null)
        {
            _dungeonTextures = new DungeonTileTextureManager(_definitionStore);
            _dungeonTextures.Load(TryLoadTexture);
        }

        _tileRenderer ??= new Rendering.DungeonTileRenderer(
            _sessionController, _characterService, _definitionStore,
            _monsterService, () => _world, _multiplayer,
            _rendering.BrokenRockStages, _rendering.TileVariants, _materialColors, _attack.SwingAnim,
            _pickupHandler,
            tryLoadTexture: TryLoadTexture,
            getTileSize: () => _rendering.TileSize,
            getUseGameGraphics: () => _renderState.Environment == ComponentRenderMode.FullGraphics,
            getCreatureSpriteScale: () => _creatureSpriteScale,
            getShowBlood: () => _renderState.Blood != ComponentRenderMode.Invisible,
            getShowCombatDebug: () => _renderState.CombatDebug != ComponentRenderMode.Invisible,
            getShowFloor: () => _renderState.ShowFloor,
            getShowExteriorWalls: () => _renderState.ShowExteriorWalls,
            getShowCorpses: () => _renderState.Corpses != ComponentRenderMode.Invisible,
            getIsCreatureDebugMode: () => _renderState.IsCreatureDebugMode);

        _tileRenderer.SetItemVisualCache(_drops.ItemVisualCache);
        _tileRenderer.SetTextures(
            _rendering.Px, _rendering.WallTex, _rendering.FloorTex, _rendering.StairsTex, _rendering.Font, _playerTex,
            _dungeonTextures, _monsterRenderer, _bodyRenderer, _playerLimbRenderer);
        _monsterRenderer?.SetItemVisualCache(_drops.ItemVisualCache);
        _tileRenderer.BloodPoolManager = _effects.BloodPoolManager;
        _tileRenderer.ConditionEffects = _effects;
        _tileRenderer.CreatureDripManager = _effects.CreatureDripManager;
        _tileRenderer.CreatureBleedScreenCamera = _creatureBleedScreenCamera;
        _effects.TileRenderer = _tileRenderer;
        _combatController.TileRenderer = _tileRenderer;

        _rendering.Contour = _contour;
        _rendering.DungeonTextures = _dungeonTextures;
        _rendering.TileRenderer = _tileRenderer;
        _rendering.PickupHandler = _pickupHandler;
        _rendering.DoorHandler = _doorHandler;
    }

    private Texture2D? TryLoadTexture(string assetName)
    {
        try
        {
            return Core.Content.Load<Texture2D>(assetName);
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException ex)
        {
            DebugLog.Log($"Failed to load texture '{assetName}': {ex.Message}", DebugLogSeverity.Warning);
            return null;
        }
        catch (IOException ex)
        {
            // DirectoryNotFoundException / FileNotFoundException can escape ContentLoadException
            // wrapping in some Nez/MonoGame paths when the asset directory doesn't exist at all.
            DebugLog.Log($"Failed to load texture '{assetName}' (IO): {ex.Message}", DebugLogSeverity.Warning);
            return null;
        }
    }

    private Texture2D? GetPlayerTexture()
    {
        return TryLoadTexture("Images/Characters/HeadAndShoulders");
    }

    // -----------------------------------------------------------------------
    //  Spatial event wiring (v4 req 15.2)
    // -----------------------------------------------------------------------

    private void SubscribeSpatialEvents()
    {
        var spatial = _sessionController.Spatial;
        if (spatial is null)
            return;

        spatial.Events.SegmentStateChanged += OnSegmentStateChanged;
        spatial.Events.EntitySegmentChanged += OnEntitySegmentChanged;
        spatial.Events.RegionBoundaryCrossed += OnRegionBoundaryCrossed;
    }

    private void UnsubscribeSpatialEvents()
    {
        var spatial = _sessionController.Spatial;
        if (spatial is null)
            return;

        spatial.Events.SegmentStateChanged -= OnSegmentStateChanged;
        spatial.Events.EntitySegmentChanged -= OnEntitySegmentChanged;
        spatial.Events.RegionBoundaryCrossed -= OnRegionBoundaryCrossed;
    }

    private void OnSegmentStateChanged(Segment segment, SegmentState oldState, SegmentState newState)
    {
        DebugLog.Log($"[SPATIAL] Segment {segment.Address} changed: {oldState} -> {newState}");
    }

    private void OnEntitySegmentChanged(SegmentAddress from, SegmentAddress to)
    {
        DebugLog.Log($"[SPATIAL] Player moved from segment {from} to {to}");
    }

    private void OnRegionBoundaryCrossed(IReadOnlyList<Region> exited, IReadOnlyList<Region> entered)
    {
        foreach (var r in exited)
            DebugLog.Log($"[SPATIAL] Exited region: {r}");
        foreach (var r in entered)
            DebugLog.Log($"[SPATIAL] Entered region: {r}");
    }
}


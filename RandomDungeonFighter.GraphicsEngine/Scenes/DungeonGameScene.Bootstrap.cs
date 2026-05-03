using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Processing;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Rendering.Contour;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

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

        try
        {
            _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
        }
        catch (Exception ex)
        {
            Nez.Debug.Error($"Failed to load ForgeAtlas: {ex.Message}");
        }

        try
        {
            var font22 = Content.LoadBitmapFont("Content/Fonts/CormorantRegular_22.fnt");
            var font28 = Content.LoadBitmapFont("Content/Fonts/CormorantRegular_28.fnt");
            _fontSmallStyle = font22 != null ? new LabelStyle { Font = font22 } : new LabelStyle();
            _fontMedStyle = font28 != null ? new LabelStyle { Font = font28 } : new LabelStyle();
        }
        catch (Exception ex)
        {
            Nez.Debug.Error($"Error loading fonts: {ex.Message}");
            _fontSmallStyle = new LabelStyle();
            _fontMedStyle = new LabelStyle();
        }

        SetupHud();
        ArenaOnStart();
        SyncPlayerCollisionFromCharacter();
    }

    public override void Unload()
    {
        UnsubscribeSpatialEvents();
        if (_combatService is not null)
            _combatService.CombatResolved -= OnCombatResolved;
        base.Unload();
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

        if (_px is null)
        {
            _px = new Texture2D(device, 1, 1);
            _px.SetData([Color.White]);
        }

        _font ??= Core.Content.Load<SpriteFont>("Fonts/DefaultFont");
        _floatingTextMgr.Font ??= _font;
        _playerLimbRenderer?.SetDebugFont(_font);

        if (_spaceRenderer is null && _px is not null)
            _spaceRenderer = new SpaceRenderer(_px, _wallTex, _tileSize, _font, _sessionController, _world);

        if (_debugOverlay is null && _px is not null)
            _debugOverlay = new DebugOverlayRenderer(
                _px, _font, () => _tileSize, _sessionController, () => _world,
                _monsterService, _creatureMeleeCombat, _materialColors,
                (door, origin, segOffX, segOffY) =>
                    _doorHandler?.GetDoorHingeScreen(door, origin, segOffX, segOffY, _tileSize)
                    ?? Vector2.Zero);

        _miningHandler ??= new MiningSwingHandler(
            _miningYield, _combatDamage, _combatOrchestrator,
            _definitionStore, _characterService, _sessionController,
            _floatingTextMgr, _swingAnim, _droppedParts, _soundService,
            isMouseOverHud: IsMouseOverHud,
            tryAttackMonster: TryPlayerAttackMonster,
            tryAttackCorpse: TryPlayerAttackCorpse,
            tryAttackDoor: d => _doorHandler?.TryAttackHoveredDoor(d) ?? false,
            invalidateWeaponCache: () => { _tileRenderer?.InvalidateWeaponCache(); RecalculatePlayerGrip(); });

        _doorHandler ??= new DoorInteractionHandler(
            _sessionController, _characterService, _definitionStore,
            _floatingTextMgr, _miningHandler, _soundService,
            getTileSize: () => _tileSize,
            getCameraPx: () => _cameraPx,
            getUseGameGraphics: () => _renderState.Environment == ComponentRenderMode.FullGraphics,
            getPx: () => _px,
            getDoorTex: () => _doorTex);

        _pickupHandler ??= new ItemPickupHandler(
            _sessionController, _characterService, _definitionStore,
            _monsterService, _floatingTextMgr,
            _droppedParts, _droppedLimbs, _droppedWeaponTextures,
            _worldDropService,
            getTileSize: () => _tileSize,
            getPx: () => _px,
            getFont: () => _font,
            getMaterialTexture: matId => _dungeonTextures?.GetMaterialTexture(matId));

        _floorTex ??= TryLoadTexture("Images/Tiles/Tiles")
                     ?? TryLoadTexture("Images/Tiles/Rock");
        _wallTex ??= TryLoadTexture("Images/Tiles/Rock");
        _brokenRockStages[0] ??= TryLoadTexture("Images/Tiles/BrokenRock1");
        _brokenRockStages[1] ??= TryLoadTexture("Images/Tiles/BrokenRock2");
        _brokenRockStages[2] ??= TryLoadTexture("Images/Tiles/BrokenRock3");
        _brokenRockStages[3] ??= TryLoadTexture("Images/Tiles/BrokenRock4");
        _doorTex ??= TryLoadTexture("Images/Tiles/DoorTop");
        _doorOpenTex ??= TryLoadTexture("Images/Tiles/DoorTopRight");

        _playerTex ??= GetPlayerTexture();

        if (_bodyRenderer is null)
        {
            _bodyRenderer = new Rendering.CharacterBodyRenderer();
            _bodyRenderer.TryLoad(TryLoadTexture);
        }

        // Initialise per-limb renderer for the player character
        if (_playerLimbRenderer is null && _px is not null)
        {
            _playerLimbRenderer = new Rendering.CreatureLimbRenderer(_px);
            _playerLimbRenderer.LimbInspectorState = _limbInspectorRuntime;
            _playerLimbRenderer.JointConstraints = JointConstraint.HumanoidDefaults;
            var character = _characterService.GetCurrentCharacter();
            if (character is not null)
            {
                var speciesId = string.IsNullOrEmpty(character.SpeciesId) ? "generic" : character.SpeciesId;
                _playerLimbRenderer.LoadSpeciesTextures(speciesId, TryLoadTexture);

                if (character.BodyParts.Count > 0)
                {
                    _playerLimbRenderer.InitializeAnimation(character.BodyParts);
                    RecalculatePlayerGrip();
                }
            }

            _playerLimbRenderer.OnAnimationEvent += HandlePlayerAnimationEvent;
            _playerLimbRenderer.SetDebugFont(_font);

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

        // Initialise monster renderer (load species sprites)
        if (_monsterRenderer is not null && _px is not null)
        {
            _monsterRenderer.Init(_px, _definitionStore, _monsterService?.ItemStorage, _font);
            if (_ellipseClipEffect is not null)
                _monsterRenderer.SetEllipseClipEffect(_ellipseClipEffect);
            if (_monsterService is not null)
            {
                foreach (var m in _monsterService.Monsters)
                {
                    _monsterRenderer.EnsureSpeciesLoaded(m.SpeciesId, m.SpritePrefix, m.DeadSpritePath, TryLoadTexture);
                }
            }
        }

        // Initialise severed limb projectile manager
        _severedLimbMgr.Init(_px);
        _severedLimbMgr.LoadTextures(TryLoadTexture); // default Orc fallback
        if (_monsterService is not null)
        {
            foreach (var m in _monsterService.Monsters)
                _severedLimbMgr.LoadTextures(TryLoadTexture, m.SpeciesId);
        }
        _bloodPoolMgr.Init(_px);
        if (_severedLimbMgr.OnLanded is null)
            _severedLimbMgr.OnLanded = (worldX, worldY, depthLevel, dungeonIndex, partType, mass, bloodVolumeLitres, bloodColorPacked) =>
        {
            if (_sessionController.CurrentDigState is not null && _worldDropService is not null)
            {
                _worldDropService.DropBodyPart(
                    partType,
                    mass,
                    new DefinitionId("orc"),
                    new DropActorContext(worldX, worldY, depthLevel, dungeonIndex, "ballistic"),
                    // worldX/worldY are already the resolved landing coordinates from SeveredLimbManager.
                    // Use ImmediatePoint to avoid a second ballistic resolver offset.
                    DropPlacementMode.ImmediatePoint);
            }
            else
            {
                // Fallback storage for modes without a dungeon PlacedObject sink (e.g. arena).
                _droppedLimbs.Add(new DroppedLimb
                {
                    PartType = partType,
                    Mass = mass,
                    WorldX = worldX,
                    WorldY = worldY,
                    DepthLevel = depthLevel,
                    DungeonIndex = dungeonIndex,
                    Texture = _severedLimbMgr.GetTexture(partType),
                    DrawSize = SeveredLimbManager.PartTypeToSize(partType)
                });
            }

            if (bloodVolumeLitres <= 0.0)
                return;

            var (flowDirX, flowDirY) = RoomFlowDirection.GetFlowVector(worldX, worldY, dungeonIndex);
            var limbId = Guid.NewGuid();

            var limbDrain = new SeveredLimbBloodDrain
            {
                LimbObjectId = limbId,
                InitialBloodLitres = bloodVolumeLitres,
                RemainingBloodLitres = bloodVolumeLitres,
                WorldX = worldX,
                WorldY = worldY,
                DepthLevel = depthLevel,
                DungeonIndex = dungeonIndex,
                BloodColorPacked = bloodColorPacked
            };
            _limbDrainService.AddDrain(limbDrain);

            _bloodPoolMgr.SpawnPool(limbId, worldX, worldY, depthLevel, dungeonIndex,
                bloodVolumeLitres, bloodColorPacked, flowDirX, flowDirY);

            var initialFlowRate = limbDrain.DecayConstant * limbDrain.InitialBloodLitres;
            var (emitter, config) = BloodDripEmitterFactory.Create(bloodColorPacked, flowDirX, flowDirY, initialFlowRate);
            var emitterEntity = CreateEntity($"blood-drip-{limbId:N}");
            emitterEntity.AddComponent(emitter);
            emitter.RenderLayer = ParticleRenderLayer;
            emitter.Play();
            _bloodDripEmitters[limbId] = (emitter, config, bloodVolumeLitres);
        };

        _grassTex ??= TryLoadTexture("Images/Tiles/Grass");
        _snowTex ??= TryLoadTexture("Images/Tiles/tile_snow");
        _stairsTex ??= TryLoadTexture("Images/Tiles/Stairs");
        _stairsEntranceTex ??= TryLoadTexture("Images/Tiles/StairsEntrance");

        if (!_tileVariantsLoadAttempted)
        {
            _tileVariantsLoadAttempted = true;
            _tileVariants[0] = TryLoadTexture("Images/Tiles/RepeatingTiles/A_digital_pixel_art_top-down_seamless_texture_show");
            _tileVariants[1] = TryLoadTexture("Images/Tiles/RepeatingTiles/A_pixel_art_top-down_dungeon_floor_tile_depicts_an");
            _tileVariants[2] = TryLoadTexture("Images/Tiles/RepeatingTiles/A_pixel_art_top-down_dungeon_floor_tile_features_w");
            _tileVariants[3] = TryLoadTexture("Images/Tiles/RepeatingTiles/A_pixel_art_top-down_seamless_dungeon_floor_tile_f");
            _tileVariants[4] = TryLoadTexture("Images/Tiles/RepeatingTiles/A_pixel_art_top-down_seamless_texture_of_stone_dun");
            _tileVariants[5] = TryLoadTexture("Images/Tiles/Stairs");
        }

        _contour ??= new ContourRenderer(device);

        if (_dungeonTextures is null)
        {
            _dungeonTextures = new DungeonTileTextureManager(_definitionStore);
            _dungeonTextures.Load(TryLoadTexture);
        }

        _tileRenderer ??= new Rendering.DungeonTileRenderer(
            _sessionController, _characterService, _definitionStore,
            _monsterService, () => _world, _multiplayer,
            _brokenRockStages, _tileVariants, _materialColors, _swingAnim,
            _pickupHandler,
            tryLoadTexture: TryLoadTexture,
            getTileSize: () => _tileSize,
            getUseGameGraphics: () => _renderState.Environment == ComponentRenderMode.FullGraphics,
            getCreatureSpriteScale: () => _creatureSpriteScale,
            getShowBlood: () => _renderState.Blood != ComponentRenderMode.Invisible,
            getShowCombatDebug: () => _renderState.CombatDebug != ComponentRenderMode.Invisible,
            getShowFloor: () => _renderState.ShowFloor,
            getShowExteriorWalls: () => _renderState.ShowExteriorWalls,
            getShowCorpses: () => _renderState.Corpses != ComponentRenderMode.Invisible,
            getIsCreatureDebugMode: () => _renderState.IsCreatureDebugMode);

        _tileRenderer.SetTextures(
            _px, _wallTex, _floorTex, _stairsTex, _font, _playerTex,
            _dungeonTextures, _monsterRenderer, _bodyRenderer, _playerLimbRenderer);
        _tileRenderer.BloodPoolManager = _bloodPoolMgr;
        _tileRenderer.CreatureDripManager = _creatureDripMgr;
        _tileRenderer.CreatureBleedScreenCamera = _creatureBleedScreenCamera;

        _contentLoaded = true;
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
}

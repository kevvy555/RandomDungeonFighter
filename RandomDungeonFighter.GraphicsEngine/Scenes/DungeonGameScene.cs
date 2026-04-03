using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Nez;
using Nez.Sprites;
using Nez.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Items.Facade;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.GraphicsEngine.GameInput;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Rendering.Contour;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using RandomDungeonFighter.CoreGameEngine.Sound;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Custom Nez Renderer that delegates drawing to DungeonGameScene.
/// </summary>
internal sealed class DungeonRenderer : Renderer
{
    private readonly DungeonGameScene _scene;
    private SpriteBatch? _spriteBatch;

    public DungeonRenderer(DungeonGameScene scene) : base(0)
    {
        _scene = scene;
    }

    public override void OnAddedToScene(Scene scene)
    {
        base.OnAddedToScene(scene);
        _spriteBatch ??= new SpriteBatch(Core.GraphicsDevice);
    }

    public override void Render(Scene scene)
    {
        if (_spriteBatch is null)
            return;

        Core.GraphicsDevice.Clear(_scene.ClearColor);
        _scene.RenderDungeon(_spriteBatch);
    }

    public override void Unload()
    {
        _spriteBatch?.Dispose();
        base.Unload();
    }
}

/// <summary>
/// A piece of floating text that drifts left or right and fades out after 1 second.
/// </summary>
internal struct FloatingText
{
    public string Text;
    public Vector2 Position;
    public float Lifetime;
    public bool DriftLeft;
}

/// <summary>
/// A part that has broken off a weapon and landed on the dungeon floor.
/// Rendered at its world tile position; right-click to pick up.
/// </summary>
internal sealed class DroppedPart
{
    public PartInstance Part;
    public float WorldX;
    public float WorldY;
    public Texture2D? Texture;
}

public sealed class DungeonGameScene : BaseScene
{
    private readonly Action _backToDungeonGen;
    private readonly Action? _onOpenCrafting;
    private readonly Action? _onOpenSaveGame;
    private readonly MultiplayerManager _multiplayer;
    private readonly CharacterService _characterService;
    private readonly MaterialColorLookup? _materialColors;
    private readonly MiningYieldService? _miningYield;
    private readonly IDefinitionStore? _definitionStore;
    private readonly IDerivedStatsService? _derivedStatsService;
    private readonly CombatDamageService? _combatDamage;
    private readonly ICombatSwingOrchestrator? _combatOrchestrator;
    private readonly NezInputActionSource _input = new();

    // ?? Sound system ??
    private SoundService? _soundService;
    private readonly GameSettings? _audioSettings;

    // ?? Monster system ??
    private MonsterService? _monsterService;
    private MonsterRenderer? _monsterRenderer;
    private bool _monstersSpawnedForLevel;
    private int _lastSpawnedDepthLevel = -1;

    private readonly GameSessionController _sessionController;
    private SegmentWorld _world;

    private SpriteFont? _font;
    private Texture2D? _px;
    private Texture2D? _floorTex;
    private Texture2D? _wallTex;
    private Texture2D?[] _brokenRockStages = new Texture2D?[4];
    private Texture2D? _doorTex;
    private Texture2D? _doorOpenTex;
    private Texture2D? _playerTex; // legacy fallback for remote players
    private Rendering.CharacterBodyRenderer? _bodyRenderer;
    private Texture2D? _grassTex;
    private Texture2D? _snowTex;
    private Texture2D? _stairsTex;

    private Texture2D?[] _tileVariants = new Texture2D?[6];
    private bool _tileVariantsLoadAttempted;

    private ContourRenderer? _contour;

    private bool _useGameGraphics = false;
    private DungeonTileTextureManager? _dungeonTextures;

    private bool _useContours = false;
    private bool _useContourMask = false;
    private bool _showDistanceField = false;
    private bool _showFloor = true;
    private bool _showInteriorWalls = false;
    private bool _showExteriorWalls = true;
    private bool _showPlayer = true;
    private float _tileSize = 72f;
    private const float MinTileSize = 1.2f;
    private const float MaxTileSize = 200f;
    private const float ZoomStep = 4f;
    private const float CameraSmoothing = 8f;
    private float _playerSizeMultiplier = 1;

    /// <summary>Smoothed player scale multiplier for stepping on/off corpses.</summary>
    private float _smoothCorpseScale = 1f;

    private Vector2 _cameraPx;
    private bool _wasSurfaceOrSpace;

    // Debug inspection camera (T/G = Z layer, U/H/J/K = free pan, R = reset)
    private int _debugZOffset;
    private Vector2 _debugCameraOffsetTiles;
    private DensityMap? _debugMap;
    private bool _debugMapDirty;
    private const float DebugCameraSpeed = 15f;

    private int _prevScrollValue;
    private MouseState _prevMouse;
    private KeyboardState _prevKeyboard;

    private bool _showDebugWindow;
    private bool _showDebugInfo = true;
    private bool _showDebugWarnings = true;
    private bool _showDebugErrors = true;
    private int _debugViewLayer = -1;
    private bool _showCellDebug = true;
    private bool _showTileCoords;
    private bool _showCombatDebug;
    private bool _showBlood = true;
    private bool _showCollisionDebug;
    private bool _showLosDebug;

    private const int HudRenderLayer = 999;
    private Stage? _hudStage;
    private SpriteAtlas? _forgeAtlas;
    private LabelStyle _fontSmallStyle;
    private LabelStyle _fontMedStyle;

    private AtlasTextButton? _backButton;
    private Label? _mapInfoValue;
    private Label? _contoursValue;
    private Label? _maskValue;
    private Label? _distFieldValue;
    private Label? _floorValue;
    private Label? _intWallsValue;
    private Label? _extWallsValue;
    private Label? _playerValue;
    private Label? _debugLayerValue;
    private Label? _zSliceValue;
    private Label? _segmentValue;
    private Label? _nearestBodyValue;

    private Table? _debugWindowRoot;
    private Table? _statusPanelTable;
    private Label? _debugLayerInfoLabel;
    private CheckBox? _debugInfoCheck;
    private CheckBox? _debugWarnCheck;
    private CheckBox? _debugErrorCheck;
    private CheckBox? _debugCellCheck;
    private readonly Label?[] _debugLogLabels = new Label?[50];

    private (int X, int Y)? _hoverTile;
    private bool _contentLoaded;

    private InventoryPopupPanel? _inventoryPopup;

    private float _digCooldown;
    private float _currentDigInterval = 0.15f; // dynamic, updated from weapon stats

    // ?? Footstep tracking ??
    private float _playerFootstepAccum;
    private const float FootstepDistanceThreshold = 0.55f;
    private float _noWeaponMessageCooldown; // throttles "need weapon" message spam
    private bool _floatingTextLeft; // alternates left/right for floating text
    private readonly List<FloatingText> _floatingTexts = new();
    private readonly List<DroppedPart> _droppedParts = new();
    private readonly Dictionary<EntityId, Texture2D?> _droppedWeaponTextures = new();
    private Rendering.ItemRenderer? _itemRenderer;
    private FancyLabel? _modeValue;
    private FancyLabel? _digCountValue;

    // ?? Equipped weapon display ??
    private RenderTarget2D? _weaponDisplayTex;
    private EntityId? _weaponDisplayCacheId;
    private int _weaponDisplayPartCount;
    private float _weaponDisplayScale = 1f;
    private EntityId? _weaponScaleLockedId; // scale is locked per weapon entity

    // Swing animation state
    private bool _swingActive;
    private float _swingTimer;
    private const float SwingDuration = 0.25f;
    private const float SwingArcDeg = 90f;

    // Resource bars (top-right, always visible)
    private StatusBar? _staminaBar;
    private StatusBar? _lifeforceBar;
    private StatusBar? _encumbranceBar;
    private StatusBar? _essenceBar;
    private StatusBar? _weaponOverallBar;
    private FancyLabel? _weaponNameLabel;
    private Table? _weaponPartsContainer;
    private readonly List<(StatusBar Bar, FancyLabel Label, EntityId PartId)> _weaponPartBars = new();

    // Debug status panel (hidden by default, toggled with F12)
    private Table? _debugStatusPanel;

    // Character attributes labels
    private FancyLabel? _attrStrength;
    private FancyLabel? _attrDexterity;
    private FancyLabel? _attrIntelligence;
    private FancyLabel? _attrCraftingSkill;
    private FancyLabel? _attrSpeed;
    private FancyLabel? _attrToughness;
    private FancyLabel? _attrHealth;

    /// <summary>
    /// Returns the appropriate SamplerState for world tile rendering.
    /// LinearClamp produces smooth filtering for high-res textures downscaled to tile size;
    /// PointClamp is used for the debug colour view where sharp pixel edges are desired.
    /// </summary>
    private SamplerState TileSamplerState => _useGameGraphics ? SamplerState.LinearClamp : SamplerState.PointClamp;

    public DungeonGameScene(CharacterService characterService, MultiplayerManager multiplayer, Action backToDungeonGen, IDefinitionStore? definitionStore = null, IDerivedStatsService? derivedStatsService = null, Action? onOpenCrafting = null, Action? onOpenSaveGame = null, GameSettings? audioSettings = null)
    {
        _characterService = characterService;
        _backToDungeonGen = backToDungeonGen;
        _multiplayer = multiplayer;
        _definitionStore = definitionStore;
        _derivedStatsService = derivedStatsService;
        _onOpenCrafting = onOpenCrafting;
        _onOpenSaveGame = onOpenSaveGame;
        _audioSettings = audioSettings;
        _materialColors = definitionStore is not null ? new MaterialColorLookup(definitionStore) : null;
        _miningYield = definitionStore is not null ? new MiningYieldService(definitionStore) : null;
        _combatDamage = definitionStore is not null && derivedStatsService is not null
            ? new CombatDamageService(definitionStore, derivedStatsService)
            : null;
        _combatOrchestrator = definitionStore is not null && derivedStatsService is not null
            ? ItemSystemFacadeFactory.CreateCombatOrchestrator(definitionStore, derivedStatsService)
            : null;

        // Monster system
        if (definitionStore is not null)
        {
            var orcConfig = new MonsterConfig(
                SpeciesId: "orc",
                DisplayName: "Orc",
                BaseHealth: 80,
                HealthRegenPerSecond: 0.5f,
                SpeedTilesPerSecond: 2.5f,
                BaseDamage: 12.0,
                AttackCooldown: 1.2f,
                AttackRange: 1.5f,
                VisionRange: 20f,
                VisionArcDegrees: 360f,
                BodyMaterialId: "mat_flesh",
                LootMaterialId: "mat_meat",
                LootCount: 2,
                MinDepthLevel: 0,
                MaxPerLevel: 2000,
                SpawnChance: 0.9f,
                SpritePrefix: "Images/Monsters/Orc/Orc",
                DeadSpritePath: "Images/Monsters/Orc/DeadOrc");

            _monsterService = new MonsterService(
                new[] { orcConfig }, definitionStore, Environment.TickCount,
                _characterService.ItemStorage,
                maxMonstersPerRoom: GameSessionStore.Current?.Config.MaxMonstersPerRoom ?? 20,
                maxMonstersPerCorridor: GameSessionStore.Current?.Config.MaxMonstersPerCorridor ?? 5,
                baseBudget: GameSessionStore.Current?.Config.MonsterBaseBudget ?? MonsterBudget.BaseBudget,
                maxPerLevelOverride: GameSessionStore.Current?.Config.MonsterMaxPerLevel ?? 0);
            _monsterRenderer = new MonsterRenderer();
        }

        var session = GameSessionStore.Current
                   ?? throw new InvalidOperationException("No active dungeon session. Please start from the lobby.");

        _sessionController = new GameSessionController(session, _multiplayer, _characterService);
        _sessionController.SetCollisionRadius(_playerSizeMultiplier * 0.5f);

        // Restore mode/position state from a previous scene transition (save, crafting, etc.)
        if (session.LastControllerSnapshot is { } snapshot)
        {
            _sessionController.RestoreSnapshot(snapshot);
            session.LastControllerSnapshot = null;
        }

        _world = _sessionController.World;

        SubscribeSpatialEvents();
    }

    public override void Initialize()
    {
        base.Initialize();

        ClearColor = Color.Black;
        AddRenderer(new DungeonRenderer(this));
        AddRenderer(new ScreenSpaceRenderer(1, HudRenderLayer));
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
    }

    public override void Update()
    {
        base.Update();

        // Track the current world reference (may change after segment swap)
        _world = _sessionController.World;

        var mouse = Mouse.GetState();
        var keyboard = Keyboard.GetState();

        _input.Update();

        if (keyboard.IsKeyDown(Keys.F12) && _prevKeyboard.IsKeyUp(Keys.F12))
        {
            _showDebugWindow = !_showDebugWindow;
            if (!_showDebugWindow)
                _debugViewLayer = -1;
            _debugWindowRoot?.SetVisible(_showDebugWindow);
            if (_debugStatusPanel is not null)
            {
                _debugStatusPanel.SetVisible(_showDebugWindow);
                // Collapse layout space when hidden so the status panel background
                // doesn't extend over the invisible debug rows.
                if (_showDebugWindow)
                {
                    if (_debugStatusPanel.GetParent() is null)
                        _statusPanelTable?.Add(_debugStatusPanel).Left();
                }
                else
                {
                    _debugStatusPanel.Remove();
                }
            }
        }

        if (keyboard.IsKeyDown(Keys.F10) && _prevKeyboard.IsKeyUp(Keys.F10))
            _useGameGraphics = !_useGameGraphics;

        if (keyboard.IsKeyDown(Keys.F9) && _prevKeyboard.IsKeyUp(Keys.F9))
            _showTileCoords = !_showTileCoords;

        if (keyboard.IsKeyDown(Keys.OemPlus) && _prevKeyboard.IsKeyUp(Keys.OemPlus))
            _showCombatDebug = !_showCombatDebug;

        if (keyboard.IsKeyDown(Keys.OemMinus) && _prevKeyboard.IsKeyUp(Keys.OemMinus))
            _showBlood = !_showBlood;

        if (keyboard.IsKeyDown(Keys.D0) && _prevKeyboard.IsKeyUp(Keys.D0))
            _showCollisionDebug = !_showCollisionDebug;

        if (keyboard.IsKeyDown(Keys.D9) && _prevKeyboard.IsKeyUp(Keys.D9))
            _showLosDebug = !_showLosDebug;

        if (keyboard.IsKeyDown(Keys.I) && _prevKeyboard.IsKeyUp(Keys.I))
        {
            _inventoryPopup?.Toggle();
        }

        if (keyboard.IsKeyDown(Keys.O) && _prevKeyboard.IsKeyUp(Keys.O))
        {
            PersistMonstersToDigState();
            _sessionController.SaveSnapshot();
            _onOpenCrafting?.Invoke();
        }

        if (keyboard.IsKeyDown(Keys.Escape) && _prevKeyboard.IsKeyUp(Keys.Escape))
        {
            PersistMonstersToDigState();
            _sessionController.SaveSnapshot();
            _onOpenSaveGame?.Invoke();
        }

        // Block all game interaction (scrolling, hover, movement, digging) while popup is open
        var popupOpen = _inventoryPopup?.IsVisible ?? false;

        var scrollDelta = mouse.ScrollWheelValue - _prevScrollValue;
        if (!popupOpen && scrollDelta != 0)
        {
            _tileSize = Math.Clamp(_tileSize + (MathF.Sign(scrollDelta) * ZoomStep), MinTileSize, MaxTileSize);
        }

        if (!popupOpen)
            UpdateHoverTile(mouse);
        else
            _hoverTile = null;

        // Hold-to-dig in underground mode, hold-to-dig on surface, click-to-attack otherwise
        _noWeaponMessageCooldown -= Time.DeltaTime;

        // Update weapon swing animation
        if (_swingActive)
        {
            _swingTimer -= Time.DeltaTime;
            if (_swingTimer <= 0f)
            {
                _swingActive = false;
                _swingTimer = 0f;
            }
        }
        var doorClickedThisFrame = false;
        if (!popupOpen && _sessionController.IsUndergroundMode)
        {
            // Door click interaction: single right-click on a door panel opens/closes it.
            // Uses sub-tile mouse world position for precise panel hit-testing.
            if (mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released)
            {
                var clickedUiDoor = false;
                if (_hudStage is not null)
                {
                    var mp = _hudStage.GetMousePosition();
                    var sc = _hudStage.ScreenToStageCoordinates(mp);
                    clickedUiDoor = _hudStage.Hit(sc) is not null;
                }
                // Compute sub-tile world position from mouse screen position
                var doorWorldX = (mouse.X + _cameraPx.X) / _tileSize;
                var doorWorldY = (mouse.Y + _cameraPx.Y) / _tileSize;
                if (!clickedUiDoor && TryClickDoor(doorWorldX, doorWorldY))
                {
                    // Door was interacted with — skip dig/attack and pickup on this click
                    _digCooldown = 0.25f;
                    doorClickedThisFrame = true;
                }
            }

            if (mouse.LeftButton == ButtonState.Pressed)
            {
                _digCooldown -= Time.DeltaTime;
                if (_digCooldown <= 0f)
                {
                    var swingCtx = PrepareSwingContext(underground: true);
                    if (!swingCtx.HasWeapon)
                    {
                        _digCooldown = 0.25f;
                        ShowNoWeaponMessage();
                    }
                    else
                    {
                        _digCooldown = swingCtx.Interval;
                        _currentDigInterval = swingCtx.Interval;
                        var clickedUi = false;
                        if (_hudStage is not null)
                        {
                            var mousePos = _hudStage.GetMousePosition();
                            var stageCoords = _hudStage.ScreenToStageCoordinates(mousePos);
                            clickedUi = _hudStage.Hit(stageCoords) is not null;
                        }

                        if (!clickedUi && _hoverTile is { } digTarget)
                        {
                            var (effectiveDmg, oreRes) = ExecuteOrchestratedSwing(
                                swingCtx, digTarget.X, digTarget.Y, underground: true);

                            // Play player swing sound
                            _soundService?.Play(GameSoundId.PlayerSwing);

                            if (effectiveDmg > 0)
                            {
                                var result = _sessionController.TryDigVoxelAt(digTarget.X, digTarget.Y, effectiveDmg, oreRes);
                                HandleMineResult(result, digTarget.X, digTarget.Y);
                                _sessionController.DrainStaminaForMining(swingCtx.Interval);
                            }

                            // Also try to hit a nearby monster or corpse with the swing
                            var swingDmg = effectiveDmg > 0 ? effectiveDmg : swingCtx.FallbackDamage;
                            var hitMonster = TryPlayerAttackMonster(swingDmg);
                            var hitCorpse = TryPlayerAttackCorpse(swingDmg);

                            // Attack a door if hovering over one
                            var hitDoor = TryAttackHoveredDoor(swingDmg);

                            // Miss sound if nothing was hit and we didn't dig a wall
                            if (!hitMonster && !hitCorpse && !hitDoor && effectiveDmg <= 0)
                                _soundService?.Play(GameSoundId.WeaponMiss);
                        }
                    }
                }
            }
            else
            {
                _digCooldown = 0f;
            }
        }
        else if (!popupOpen && _sessionController.IsSurfaceMode)
        {
            if (mouse.LeftButton == ButtonState.Pressed)
            {
                _digCooldown -= Time.DeltaTime;
                if (_digCooldown <= 0f)
                {
                    var swingCtx = PrepareSwingContext(underground: false);
                    if (!swingCtx.HasWeapon)
                    {
                        _digCooldown = 0.25f;
                        ShowNoWeaponMessage();
                    }
                    else
                    {
                        _digCooldown = swingCtx.Interval;
                        _currentDigInterval = swingCtx.Interval;
                        var clickedUi = false;
                        if (_hudStage is not null)
                        {
                            var mousePos = _hudStage.GetMousePosition();
                            var stageCoords = _hudStage.ScreenToStageCoordinates(mousePos);
                            clickedUi = _hudStage.Hit(stageCoords) is not null;
                        }

                        if (!clickedUi && _hoverTile is { } digTarget)
                        {
                            var (effectiveDmg, oreRes) = ExecuteOrchestratedSwing(
                                swingCtx, digTarget.X, digTarget.Y, underground: false);

                            // Play player swing sound
                            _soundService?.Play(GameSoundId.PlayerSwing);

                            if (effectiveDmg > 0)
                            {
                                var result = _sessionController.TryDigSurfaceTile(digTarget.X, digTarget.Y, effectiveDmg, oreRes);
                                HandleMineResult(result, digTarget.X, digTarget.Y);
                                _sessionController.DrainStaminaForMining(swingCtx.Interval);
                            }

                            // Also try to hit a nearby monster or corpse with the swing
                            var surfaceSwingDmg = effectiveDmg > 0 ? effectiveDmg : swingCtx.FallbackDamage;
                            var hitMonster = TryPlayerAttackMonster(surfaceSwingDmg);
                            var hitCorpse = TryPlayerAttackCorpse(surfaceSwingDmg);
                        }
                    }
                }
            }
            else
            {
                _digCooldown = 0f;
            }
        }
        else if (!popupOpen && mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
        {
            var clickedUi = false;
            if (_hudStage is not null)
            {
                var mousePos = _hudStage.GetMousePosition();
                var stageCoords = _hudStage.ScreenToStageCoordinates(mousePos);
                clickedUi = _hudStage.Hit(stageCoords) is not null;
            }

            if (!clickedUi)
            {
                var damage = _characterService.GetCurrentCharacter()?.BaseDamage ?? 10f;

                _soundService?.Play(GameSoundId.PlayerSwing);

                if (_hoverTile is { } target)
                    _sessionController.TryAttackAt(target.X, target.Y, damage);
                else
                    _sessionController.TryAttack(damage);

                if (!TryPlayerAttackMonster(damage) && !TryPlayerAttackCorpse(damage))
                    _soundService?.Play(GameSoundId.WeaponMiss);

                _swingActive = true;
                _swingTimer = SwingDuration;
            }
        }

        // Right-click: pick up dropped parts, weapons, or loot keys from corpses
        // Skip if a door was already interacted with on this frame
        if (!popupOpen && !doorClickedThisFrame && mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released
            && (_droppedParts.Count > 0 || (_monsterService is not null
                && (_monsterService.DroppedItems.Count > 0 || _monsterService.Corpses.Count > 0))))
        {
            var clickedUi = false;
            if (_hudStage is not null)
            {
                var mousePos = _hudStage.GetMousePosition();
                var stageCoords = _hudStage.ScreenToStageCoordinates(mousePos);
                clickedUi = _hudStage.Hit(stageCoords) is not null;
            }

            if (!clickedUi)
            {
                // Convert screen mouse position to world tile coordinates
                var worldX = (mouse.X + _cameraPx.X) / _tileSize;
                var worldY = (mouse.Y + _cameraPx.Y) / _tileSize;
                var clickPos = new Vector2(worldX, worldY);
                if (!TryLootCorpseKey(clickPos))
                    if (!TryPickupDroppedPart(clickPos))
                        TryPickupDroppedWeapon(clickPos);
            }
        }

        var input = popupOpen
            ? new InputState(false, false, false, false)
            : new InputState(
                Up: _input.IsPressed(InputAction.MoveUp),
                Down: _input.IsPressed(InputAction.MoveDown),
                Left: _input.IsPressed(InputAction.MoveLeft),
                Right: _input.IsPressed(InputAction.MoveRight),
                TurnLeft: _input.IsPressed(InputAction.TurnLeft),
                TurnRight: _input.IsPressed(InputAction.TurnRight),
                StrafeLeft: _input.IsPressed(InputAction.StrafeLeft),
                StrafeRight: _input.IsPressed(InputAction.StrafeRight),
                Run: _input.IsPressed(InputAction.Run),
                Jump: _input.IsPressed(InputAction.Jump));

        var prevSegment = _world.Player.Position.Segment;

        _sessionController.Update(input, Time.DeltaTime);

        // Update character body walk animation
        var isMoving = input.Up || input.Down || input.StrafeLeft || input.StrafeRight;
        _bodyRenderer?.Update(Time.DeltaTime, isMoving);

        // ?? Sound system per-frame update ?????????????????????????????
        if (_soundService is not null)
        {
            _soundService.Update(Time.DeltaTime);

            // Keep listener position in sync with player (absolute coords)
            var seg = _world.Player.Position.Segment;
            var segSize = _sessionController.Session.Config.SegmentSizeTiles;
            var listenX = (float)(seg.SegX * segSize + _world.Player.X);
            var listenY = (float)(seg.SegY * segSize + _world.Player.Y);
            _soundService.SetListenerPosition(listenX, listenY);

            // Player footsteps
            if (isMoving && _sessionController.IsUndergroundMode)
            {
                _playerFootstepAccum += _sessionController.SpeedTilesPerSecond * Time.DeltaTime;
                if (_playerFootstepAccum >= FootstepDistanceThreshold)
                {
                    _playerFootstepAccum -= FootstepDistanceThreshold;
                    _soundService.Play(GameSoundId.PlayerFootstep);
                }
            }
            else
            {
                _playerFootstepAccum = 0f;
            }
        }

        // Re-sync world reference after potential segment swap
        _world = _sessionController.World;
        var newSegment = _world.Player.Position.Segment;

        // When a segment swap wraps the player coordinates, offset the camera by the
        // same amount so the view stays visually continuous instead of jumping.
        // In surface mode the player never moves from centre, so no offset is needed.
        if (prevSegment != newSegment && !_sessionController.IsSurfaceMode && !_sessionController.IsSpaceMode)
        {
            var segSize = _sessionController.Session.Config.SegmentSizeTiles;
            _cameraPx.X -= (float)(newSegment.SegX - prevSegment.SegX) * segSize * _tileSize;
            _cameraPx.Y -= (float)(newSegment.SegY - prevSegment.SegY) * segSize * _tileSize;
        }

        if (_input.WasPressed(InputAction.SpeedUp)) _sessionController.SpeedTilesPerSecond = Math.Min(40f, _sessionController.SpeedTilesPerSecond + 2f);
        if (_input.WasPressed(InputAction.SpeedDown)) _sessionController.SpeedTilesPerSecond = Math.Max(2f, _sessionController.SpeedTilesPerSecond - 2f);
        if (_input.WasPressed(InputAction.ToggleContours)) _useContours = !_useContours;
        if (_input.WasPressed(InputAction.ToggleMask)) _useContourMask = !_useContourMask;
        if (_input.WasPressed(InputAction.ToggleDistanceField)) _showDistanceField = !_showDistanceField;
        if (_input.WasPressed(InputAction.ToggleFloor)) _showFloor = !_showFloor;
        if (_input.WasPressed(InputAction.ToggleInteriorWalls)) _showInteriorWalls = !_showInteriorWalls;
        if (_input.WasPressed(InputAction.ToggleExteriorWalls)) _showExteriorWalls = !_showExteriorWalls;
        if (_input.WasPressed(InputAction.TogglePlayer)) _showPlayer = !_showPlayer;
        if (_input.WasPressed(InputAction.LevelUp)) _sessionController.TryChangePlayerLayer(-1);
        if (_input.WasPressed(InputAction.LevelDown)) _sessionController.TryChangePlayerLayer(1);

        if (_sessionController.IsSpaceMode)
        {
            if (_input.IsPressed(InputAction.MoveZUp))
                _sessionController.AdjustSpaceZ(_sessionController.SpeedTilesPerSecond * Time.DeltaTime);
            if (_input.IsPressed(InputAction.MoveZDown))
                _sessionController.AdjustSpaceZ(-_sessionController.SpeedTilesPerSecond * Time.DeltaTime);
        }
        else if (_sessionController.IsSurfaceMode)
        {
            if (_input.IsPressed(InputAction.MoveZUp))
                _sessionController.AdjustAltitude(_sessionController.SpeedTilesPerSecond * Time.DeltaTime);
            if (_input.WasPressed(InputAction.MoveZDown))
                _sessionController.EnterUnderground();
            if (_input.WasPressed(InputAction.CycleEntryNext))
            {
                _sessionController.CycleSurfaceEntry(1);
                _world = _sessionController.World;
            }
            if (_input.WasPressed(InputAction.CycleEntryPrev))
            {
                _sessionController.CycleSurfaceEntry(-1);
                _world = _sessionController.World;
            }
        }
        else if (_sessionController.IsUndergroundMode)
        {
            // Debug inspection: T/G = Z layer up/down, U/H/J/K = free camera pan, R = reset
            var tPressed = keyboard.IsKeyDown(Keys.T) && _prevKeyboard.IsKeyUp(Keys.T);
            var gPressed = keyboard.IsKeyDown(Keys.G) && _prevKeyboard.IsKeyUp(Keys.G);
            var rPressed = keyboard.IsKeyDown(Keys.R) && _prevKeyboard.IsKeyUp(Keys.R);
            if (tPressed) { _debugZOffset++; _debugMapDirty = true; }
            if (gPressed) { _debugZOffset--; _debugMapDirty = true; }
            if (keyboard.IsKeyDown(Keys.U)) _debugCameraOffsetTiles.Y -= DebugCameraSpeed * Time.DeltaTime;
            if (keyboard.IsKeyDown(Keys.J)) _debugCameraOffsetTiles.Y += DebugCameraSpeed * Time.DeltaTime;
            if (keyboard.IsKeyDown(Keys.H)) _debugCameraOffsetTiles.X -= DebugCameraSpeed * Time.DeltaTime;
            if (keyboard.IsKeyDown(Keys.K)) _debugCameraOffsetTiles.X += DebugCameraSpeed * Time.DeltaTime;
            var rConsumedByDebug = false;
            if (rPressed && (_debugZOffset != 0 || _debugCameraOffsetTiles != Vector2.Zero))
            {
                _debugZOffset = 0;
                _debugCameraOffsetTiles = Vector2.Zero;
                _debugMap = null;
                _debugMapDirty = false;
                rConsumedByDebug = true;
            }

            if (_input.WasPressed(InputAction.MoveZUp) && !rConsumedByDebug)
            {
                // Try going up one Z-level first; only exit to surface
                // if that fails (player is at the topmost underground level).
                if (_sessionController.TryStairsZLevel(-1))
                {
                    _world = _sessionController.World;
                }
                else if (_sessionController.TrySurfaceExit())
                {
                    _world = _sessionController.World;
                }
            }
            if (_input.WasPressed(InputAction.MoveZDown))
            {
                if (_sessionController.TryStairsZLevel(1))
                    _world = _sessionController.World;
            }
        }
        else
        {
            if (_input.WasPressed(InputAction.MoveZUp))
            {
                if (_sessionController.TryChangeZLevel(-1))
                    _world = _sessionController.World;
            }
            if (_input.WasPressed(InputAction.MoveZDown))
            {
                if (_sessionController.TryChangeZLevel(1))
                    _world = _sessionController.World;
            }
        }

        // Regenerate stamina between swings
        RegenerateStamina();

        // Regenerate lifeforce by consuming essence
        RegenerateLifeforce();

        // Update monster system (underground only)
        if (_sessionController.IsUndergroundMode && _monsterService is not null)
        {
            UpdateMonsters(Time.DeltaTime);
        }

        UpdateHudLabels();
        UpdateFloatingTexts();

        _prevScrollValue = mouse.ScrollWheelValue;
        _prevMouse = mouse;
        _prevKeyboard = keyboard;
    }

    internal void RenderDungeon(SpriteBatch sb)
    {
        EnsureLoadedContent();

        var map = _world.Map;

        // When inspecting a different Z layer, build a separate density map for that slice
        if (_debugZOffset != 0)
        {
            if (_debugMap is null || _debugMap.Width != map.Width || _debugMap.Height != map.Height)
            {
                _debugMap = new DensityMap(map.Width, map.Height);
                _debugMapDirty = true;
            }
            if (_debugMapDirty)
            {
                _sessionController.BuildDebugMap(_debugZOffset, _debugMap);
                _debugMapDirty = false;
            }
            map = _debugMap;
        }

        var vp = Core.GraphicsDevice.Viewport;

        var viewW = vp.Width;
        var viewH = vp.Height;
        var mapWpx = map.Width * _tileSize;
        var mapHpx = map.Height * _tileSize;

        var playerCenterPx = new Vector2(
            _world.Player.X * _tileSize,
            _world.Player.Y * _tileSize);

        var desiredCam = playerCenterPx - new Vector2(viewW * 0.5f, viewH * 0.5f);

        // Only clamp camera in legacy (non-spatial) mode; spatial mode uses continuous camera
        if (_sessionController.Spatial is null)
        {
            var maxCam = new Vector2(
                MathF.Max(0, mapWpx - viewW),
                MathF.Max(0, mapHpx - viewH));
            desiredCam.X = Math.Clamp(desiredCam.X, 0f, maxCam.X);
            desiredCam.Y = Math.Clamp(desiredCam.Y, 0f, maxCam.Y);
        }

        // In surface mode the player position includes a sub-tile fractional offset
        // that wraps when a tile grid boundary is crossed. Camera smoothing would lag
        // behind that wrap, causing a visible hitch every tile. Instant tracking lets
        // the position-wrap and tile-shift cancel out perfectly.
        var isSurfaceOrSpace = _sessionController.IsSurfaceMode || _sessionController.IsSpaceMode;
        if (isSurfaceOrSpace)
        {
            _cameraPx = desiredCam;
        }
        else if (_wasSurfaceOrSpace)
        {
            // Snap camera on the first frame after leaving surface/space mode
            // (e.g., entering underground) so the transition is seamless.
            _cameraPx = desiredCam;
        }
        else
        {
            var smoothing = 1f - MathF.Exp(-CameraSmoothing * Time.DeltaTime);
            _cameraPx = Vector2.Lerp(_cameraPx, desiredCam, smoothing);
        }

        _wasSurfaceOrSpace = isSurfaceOrSpace;

        var origin = -_cameraPx - _debugCameraOffsetTiles * _tileSize;

        if (_sessionController.IsSpaceMode)
        {
            DrawSpaceView(sb, origin);
            return;
        }

        if (_debugViewLayer >= 0)
        {
            DrawLayerDebugView(sb, origin, _debugViewLayer);
            DrawTileDurability(sb, origin);
            DrawFloatingTexts(sb);
            return;
        }

        var playerLayer = GetPlayerLayer();
        if (playerLayer > 0 && !(_useContourMask && _contour is not null))
        {
            DrawLayerDebugView(sb, origin, playerLayer);

            if (_useContours && _contour is not null)
            {
                sb.Begin(samplerState: SamplerState.PointClamp);
                _contour.Draw(sb, _world, origin, _tileSize);
                sb.End();
            }

            if (_showPlayer)
            {
                sb.Begin(samplerState: SamplerState.PointClamp);
                DrawMonsters(sb, origin);
                DrawPlayerSprite(sb, origin);
                DrawEquippedWeapon(sb, origin);
                DrawDroppedParts(sb, origin);
                sb.End();
            }

            DrawTileDurability(sb, origin);
            DrawFloatingTexts(sb);
            return;
        }

        if (_useContourMask && _contour is not null)
        {
            DrawContourMaskPath(sb, origin, map);
            return;
        }

        DrawBasicTilePath(sb, origin, map);
    }

    private void DrawContourMaskPath(SpriteBatch sb, Vector2 origin, DensityMap map)
    {
        var device = Core.GraphicsDevice;
        device.Clear(ClearOptions.Target | ClearOptions.Stencil, Color.Black, 0f, 0);

        var stencilWrite = new DepthStencilState
        {
            StencilEnable = true,
            StencilFunction = CompareFunction.Always,
            StencilPass = StencilOperation.Replace,
            ReferenceStencil = 1,
            StencilMask = 0xFF,
            StencilWriteMask = 0xFF,
            DepthBufferEnable = false
        };

        var stencilClear = new DepthStencilState
        {
            StencilEnable = true,
            StencilFunction = CompareFunction.Always,
            StencilPass = StencilOperation.Replace,
            ReferenceStencil = 0,
            StencilMask = 0xFF,
            StencilWriteMask = 0xFF,
            DepthBufferEnable = false
        };

        device.BlendState = BlendState.Opaque;
        device.RasterizerState = RasterizerState.CullNone;

        device.DepthStencilState = stencilWrite;
        _contour!.DrawStencilMask(_world, origin, _tileSize, isExterior: true);

        device.DepthStencilState = stencilClear;
        _contour.DrawStencilMask(_world, origin, _tileSize, isExterior: false);

        var stencilInside = new DepthStencilState
        {
            StencilEnable = true,
            StencilFunction = CompareFunction.Equal,
            StencilPass = StencilOperation.Keep,
            ReferenceStencil = 1,
            DepthBufferEnable = false
        };

        var stencilOutside = new DepthStencilState
        {
            StencilEnable = true,
            StencilFunction = CompareFunction.NotEqual,
            StencilPass = StencilOperation.Keep,
            ReferenceStencil = 1,
            DepthBufferEnable = false
        };

        if (_showFloor)
        {
            sb.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilInside);
            if (_px is not null)
            {
                for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                {
                    var r = new Rectangle(
                        (int)(origin.X + (x * _tileSize)),
                        (int)(origin.Y + (y * _tileSize)),
                        (int)_tileSize,
                        (int)_tileSize);

                    var tex = _floorTex;
                    if (tex is not null)
                        sb.Draw(tex, r, Color.White);
                    else
                        sb.Draw(_px, r, new Color(15, 15, 20));
                }
            }
            sb.End();
        }

        if (_showInteriorWalls)
        {
            sb.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilInside);
            if (_px is not null)
            {
                for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                {
                    var isSolid = map.Sample(x, y) > 0;
                    if (!isSolid)
                        continue;

                    var r = new Rectangle(
                        (int)(origin.X + (x * _tileSize)),
                        (int)(origin.Y + (y * _tileSize)),
                        (int)_tileSize,
                        (int)_tileSize);

                    var tex = _wallTex;
                    if (tex is not null)
                        sb.Draw(tex, r, Color.White);
                    else
                        sb.Draw(_px, r, new Color(35, 35, 45));
                }
            }
            sb.End();
        }

        if (_showExteriorWalls)
        {
            sb.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilOutside);
            if (_px is not null)
            {
                for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                {
                    var r = new Rectangle(
                        (int)(origin.X + (x * _tileSize)),
                        (int)(origin.Y + (y * _tileSize)),
                        (int)_tileSize,
                        (int)_tileSize);

                    var tex = _wallTex;
                    if (tex is not null)
                        sb.Draw(tex, r, Color.White);
                    else
                        sb.Draw(_px, r, new Color(35, 35, 45));
                }
            }
            sb.End();
        }

        if (_showDistanceField && _px is not null)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            const float maxDist = 3f;
            for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                var cx = x + 0.5f;
                var cy = y + 0.5f;
                var dist = _world.GetDistanceToWall(cx, cy);
                var t = Math.Clamp(1f - (dist / maxDist), 0f, 1f);
                if (t <= 0f)
                    continue;

                var r = new Rectangle(
                    (int)(origin.X + (x * _tileSize)),
                    (int)(origin.Y + (y * _tileSize)),
                    (int)_tileSize,
                    (int)_tileSize);

                sb.Draw(_px, r, new Color(1f, 0f, 0f, t * 0.6f));
            }
            sb.End();
        }

        DrawFloorHoles(sb, origin, stencilInside);

        if (_sessionController.IsUndergroundMode)
            DrawDoorInstances(sb, origin);

        if (_showPlayer)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            DrawMonsters(sb, origin);
            DrawPlayerSprite(sb, origin);
            DrawEquippedWeapon(sb, origin);
            DrawRemotePlayers(sb, origin);
            DrawDroppedParts(sb, origin);
            sb.End();
        }

        device.DepthStencilState = DepthStencilState.None;

        if (_useContours)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            _contour.Draw(sb, _world, origin, _tileSize);
            sb.End();
        }

        DrawCollisionDebug(sb, origin);
        DrawLosDebug(sb, origin);
        DrawTileDurability(sb, origin);
    }

    private void DrawBasicTilePath(SpriteBatch sb, Vector2 origin, DensityMap map)
    {
        // Skip neighbor rendering in surface mode — neighbors have non-projected density maps
        if (!_sessionController.IsSurfaceMode)
            DrawNeighborSegments(sb, origin);

        // In celestial body mode (no dungeon layout), use rock texture for all tiles
        var rockMode = _sessionController.Session.Layout is null && _sessionController.Spatial is not null;
        var surfaceTiles = _sessionController.SurfaceTileTypes;
        var underground = _sessionController.IsUndergroundMode;

        // Render transparent depth layers showing the sphere curving away
        // (only in cross-section mode, not surface or underground mode)
        if (rockMode && !_sessionController.IsSurfaceMode && !underground)
            DrawSphereDepthLayers(sb, origin);

        // Draw departure transition layers (stars + planet disc) behind the fading surface tiles
        if (_sessionController.IsSurfaceMode && _sessionController.SurfaceAltitude > 0)
            DrawDepartureTransition(sb);

        sb.Begin(samplerState: TileSamplerState);

        // Compute altitude-based opacity so surface fades as the player flies up
        var altitudeOpacity = 1f;
        if (_sessionController.IsSurfaceMode && _sessionController.SurfaceAltitude > 0)
        {
            const float maxFadeAltitude = 10f;
            altitudeOpacity = Math.Max(0f, 1f - (float)(_sessionController.SurfaceAltitude / maxFadeAltitude));
        }
        var tint = Color.White * altitudeOpacity;

        if (_px is not null)
        {
            for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                var density = map.Sample(x, y);
                var solid = density > 0;

                if (underground)
                {
                    var tileType = map.SampleType(x, y);
                    if (tileType == VoxelTileType.OutsideSphere)
                        continue;

                    var r = new Rectangle(
                        (int)(origin.X + (x * _tileSize)),
                        (int)(origin.Y + (y * _tileSize)),
                        (int)_tileSize,
                        (int)_tileSize);

                    // Game graphics mode: textured tiles instead of debug colours
                    if (_useGameGraphics && _dungeonTextures is not null && _dungeonTextures.IsLoaded)
                    {
                        DrawUndergroundGameTile(sb, map, x, y, r, tileType, _world.Player.Position.Segment);
                        continue;
                    }

                    // Stairs get a dedicated texture with rotation and subtype tint
                    if (tileType == VoxelTileType.Stairs)
                    {
                        DrawStairTile(sb, r, map.SampleDirection(x, y), map.SampleMarker(x, y));
                        continue;
                    }

                    // Stair-related junctions: use the stair texture with the
                    // appropriate subtype tint instead of a flat colour block.
                    if (tileType == VoxelTileType.JunctionEntrance)
                    {
                        DrawStairTile(sb, r, map.SampleDirection(x, y), (byte)6);
                        continue;
                    }
                    if (tileType == VoxelTileType.JunctionStairs)
                    {
                        // Could be CorridorToStairsTop (4) or CorridorToStairsBottom (8);
                        // use the marker stored on the tile for the correct tint.
                        DrawStairTile(sb, r, map.SampleDirection(x, y), map.SampleMarker(x, y));
                        continue;
                    }
                    if (tileType == VoxelTileType.JunctionRoomStairs)
                    {
                        DrawStairTile(sb, r, map.SampleDirection(x, y), (byte)7);
                        continue;
                    }

                    var tileColor = tileType switch
                    {
                        VoxelTileType.Rock      => MaterialTileColor(map, x, y, new Color(80, 80, 80)),
                        VoxelTileType.Floor     => new Color(128, 0, 200),
                        VoxelTileType.Shaft     => new Color(220, 50, 50),
                        VoxelTileType.Room      => new Color(30, 160, 60),
                        VoxelTileType.Corridor  => new Color(100, 180, 220),
                        VoxelTileType.Door      => new Color(100, 180, 220), // same as Corridor
                        VoxelTileType.JunctionCross => new Color(255, 105, 180),
                        VoxelTileType.JunctionT     => new Color(255, 220, 50),
                        VoxelTileType.JunctionRight => new Color(255, 140, 0),
                        VoxelTileType.JunctionLeft  => new Color(0, 0, 139),
                        VoxelTileType.JunctionDeadEnd    => new Color(180, 30, 30),
                        _                       => new Color(50, 50, 50),
                    };
                    sb.Draw(_px, r, tileColor);

                    if (tileType == VoxelTileType.Shaft && _font is not null)
                    {
                        var arrow = "v";
                        var arrowSize = _font.MeasureString(arrow);
                        var arrowScale = (_tileSize * 0.5f) / Math.Max(arrowSize.X, arrowSize.Y);
                        var scaledSize = arrowSize * arrowScale;
                        var arrowPos = new Vector2(
                            r.X + (r.Width - scaledSize.X) * 0.5f,
                            r.Y + (r.Height - scaledSize.Y) * 0.5f);
                        sb.DrawString(_font, arrow, arrowPos + Vector2.One, Color.Black * 0.5f,
                            0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
                        sb.DrawString(_font, arrow, arrowPos, Color.White * 0.7f,
                            0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
                    }

                    var tileMarker = map.SampleMarker(x, y);
                    if (tileMarker == 1 && _font is not null)
                    {
                        DrawDirectionArrow(sb, r, map.SampleDirection(x, y));
                    }
                    else if (tileMarker >= 2 && tileMarker <= 3 && _px is not null)
                    {
                        var mSize = Math.Max(2, (int)(_tileSize * 0.2f));
                        var mRect = new Rectangle(
                            r.X + (r.Width - mSize) / 2,
                            r.Y + (r.Height - mSize) / 2,
                            mSize, mSize);
                        sb.Draw(_px, mRect, tileMarker == 2 ? Color.Black : Color.LightGray);
                    }
                    {
                        var jEdgeSides = JunctionConnectedSides(tileType, map.SampleDirection(x, y));
                        if (jEdgeSides != 0) DrawEdgeLines(sb, r, jEdgeSides);
                    }
                    continue;
                }

                // In rockMode, solid tiles are void (outside sphere) — don't render them
                if (rockMode && solid)
                    continue;

                if (solid && !_showExteriorWalls)
                    continue;
                if (!solid && !_showFloor)
                    continue;

                var rect = new Rectangle(
                    (int)(origin.X + (x * _tileSize)),
                    (int)(origin.Y + (y * _tileSize)),
                    (int)_tileSize,
                    (int)_tileSize);

                Texture2D? tex2;
                if (rockMode && surfaceTiles is not null && !solid && surfaceTiles[y, x] == 2 && _snowTex is not null)
                    tex2 = _snowTex;
                else if (rockMode && surfaceTiles is not null && !solid && surfaceTiles[y, x] == 1 && _grassTex is not null)
                    tex2 = _grassTex;
                else
                    tex2 = (solid || rockMode) ? _wallTex : _floorTex;

                if (tex2 is not null)
                    sb.Draw(tex2, rect, tint);
                else
                    sb.Draw(_px, rect, (solid ? new Color(35, 35, 45) : new Color(15, 15, 20)) * altitudeOpacity);

                // Draw surface dungeon entries as stairs markers
                if (!solid && _px is not null
                    && _sessionController.SurfaceEntryOverlay is { } entryOverlay
                    && y < entryOverlay.GetLength(0) && x < entryOverlay.GetLength(1)
                    && entryOverlay[y, x])
                {
                    sb.Draw(_px, rect, new Color(160, 120, 60, 220) * altitudeOpacity);
                    if (_font is not null)
                    {
                        var arrow = "v";
                        var arrowSize = _font.MeasureString(arrow);
                        var arrowScale = (_tileSize * 0.6f) / Math.Max(arrowSize.X, arrowSize.Y);
                        var scaledSize = arrowSize * arrowScale;
                        var arrowPos = new Vector2(
                            rect.X + (rect.Width - scaledSize.X) * 0.5f,
                            rect.Y + (rect.Height - scaledSize.Y) * 0.5f);
                        sb.DrawString(_font, arrow, arrowPos + Vector2.One, Color.Black * 0.5f * altitudeOpacity,
                            0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
                        sb.DrawString(_font, arrow, arrowPos, Color.White * altitudeOpacity,
                            0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
                    }
                }
                // Highlight other dug surface areas with gold overlay (non-entry digs)
                else if (!solid && _px is not null
                    && _sessionController.SurfaceDugOverlay is { } dugOverlay
                    && y < dugOverlay.GetLength(0) && x < dugOverlay.GetLength(1)
                    && dugOverlay[y, x])
                {
                    sb.Draw(_px, rect, new Color(255, 200, 30, 200) * altitudeOpacity);
                }
            }

            DrawFloorHoles(sb, origin);

            if (_showPlayer)
            {
                DrawMonsters(sb, origin);
                DrawPlayerSprite(sb, origin);
                DrawEquippedWeapon(sb, origin);
                DrawRemotePlayers(sb, origin);
            }

            DrawDroppedParts(sb, origin);
        }

        sb.End();

        if (underground)
            DrawDoorInstances(sb, origin);

        if (_useContours && _contour is not null)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            _contour.Draw(sb, _world, origin, _tileSize);
            sb.End();
        }

        DrawCollisionDebug(sb, origin);
        DrawLosDebug(sb, origin);
        DrawTileDurability(sb, origin);

        if (underground)
        {
            if (!_useGameGraphics)
                DrawStructureHoverOutline(sb, origin, map);
            DrawStructureInfoPanel(sb, map);
            if (!_useGameGraphics)
                DrawTileLegend(sb);
        }

        if (_showTileCoords)
        {
            DrawSegmentLabels(sb, origin);
            DrawTileCoordinates(sb, origin, map);
        }

        DrawFloatingTexts(sb);
    }

    // -----------------------------------------------------------------------
    //  Surface-to-space departure transition
    // -----------------------------------------------------------------------

    /// <summary>
    /// Orchestrates the departure transition layers drawn behind the fading surface tiles.
    /// As altitude increases: stars fade in, then a shrinking planet disc appears, giving
    /// the illusion of zooming out from the planet before the space view takes over.
    /// </summary>
    private void DrawDepartureTransition(SpriteBatch sb)
    {
        var altitude = _sessionController.SurfaceAltitude;
        if (altitude <= 0)
            return;

        // Stars fade in over altitude 0 ? 10
        var starOpacity = (float)Math.Clamp(altitude / 10.0, 0.0, 1.0);
        if (starOpacity > 0.01f)
            DrawTransitionStarField(sb, starOpacity);

        // Planet disc fades in over altitude 2 ? 8, then stays visible while shrinking
        var discOpacity = (float)Math.Clamp((altitude - 2.0) / 6.0, 0.0, 1.0);
        if (discOpacity > 0.01f)
            DrawDeparturePlanetDisc(sb, discOpacity);
    }

    /// <summary>
    /// Draws a screen-fixed star field for the departure transition.
    /// Uses a hash offset so these stars don't overlap with the space-mode star field.
    /// </summary>
    private void DrawTransitionStarField(SpriteBatch sb, float opacity)
    {
        if (_px is null)
            return;

        var vp = Core.GraphicsDevice.Viewport;
        var tilesX = (int)(vp.Width / _tileSize) + 2;
        var tilesY = (int)(vp.Height / _tileSize) + 2;

        sb.Begin(samplerState: SamplerState.PointClamp);
        for (var ty = 0; ty < tilesY; ty++)
        for (var tx = 0; tx < tilesX; tx++)
        {
            // Offset by 10000 to avoid hash collision with the space star field
            var h = HashStarPosition(tx + 10000, ty + 10000);
            if (h % 13 != 0)
                continue;

            var brightness = (0.3f + (h % 100) / 143f) * opacity;
            var starSize = 1 + (h % 3);
            var offsetX = (h % 7) * (_tileSize / 7f);
            var offsetY = ((h / 7) % 7) * (_tileSize / 7f);

            sb.Draw(_px, new Rectangle(
                (int)(tx * _tileSize + offsetX),
                (int)(ty * _tileSize + offsetY),
                starSize, starSize), Color.White * brightness);
        }
        sb.End();
    }

    /// <summary>
    /// Draws a planet disc at screen centre that shrinks with altitude using perspective.
    /// At low altitude the disc fills most of the viewport; as the player rises it shrinks
    /// to match the size it would appear at in the space view.
    /// </summary>
    private void DrawDeparturePlanetDisc(SpriteBatch sb, float opacity)
    {
        if (_px is null)
            return;

        var sphere = _sessionController.FindSphereShape();
        if (sphere is null)
            return;

        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var tileUnit = 1.0 / segSize;

        // Full planet radius in pixels (as if seen from surface distance = 0)
        var fullRadiusPx = (float)(sphere.Radius * segSize * _tileSize);

        // Player distance from sphere centre in world units
        var playerDist = sphere.Radius + (_sessionController.SurfaceAltitude * tileUnit);
        if (playerDist < 0.001)
            return;

        // Perspective: apparent radius shrinks as player moves away
        var discPixelRadius = (float)(fullRadiusPx * sphere.Radius / playerDist);

        var vp = Core.GraphicsDevice.Viewport;
        var centerX = vp.Width * 0.5f;
        var centerY = vp.Height * 0.5f;

        // Determine the visible tile range around the disc, clamped to viewport
        var discLeft = centerX - discPixelRadius;
        var discTop = centerY - discPixelRadius;
        var discRight = centerX + discPixelRadius;
        var discBottom = centerY + discPixelRadius;

        var startTx = Math.Max(0, (int)MathF.Floor(discLeft / _tileSize));
        var startTy = Math.Max(0, (int)MathF.Floor(discTop / _tileSize));
        var endTx = Math.Min((int)(vp.Width / _tileSize) + 1, (int)MathF.Ceiling(discRight / _tileSize));
        var endTy = Math.Min((int)(vp.Height / _tileSize) + 1, (int)MathF.Ceiling(discBottom / _tileSize));

        if (startTx >= endTx || startTy >= endTy)
            return;

        // Pick the planet colour
        var nearest = _sessionController.FindNearestSphere();
        var baseColor = nearest is not null ? GetPlanetColor(nearest.Value.Region.Name) : new Color(100, 80, 60);
        var color = baseColor * opacity;
        var tex = _wallTex ?? _px;
        var radiusSq = discPixelRadius * discPixelRadius;

        sb.Begin(samplerState: SamplerState.PointClamp);
        for (var ty = startTy; ty <= endTy; ty++)
        for (var tx = startTx; tx <= endTx; tx++)
        {
            var tileCenterX = tx * _tileSize + _tileSize * 0.5f;
            var tileCenterY = ty * _tileSize + _tileSize * 0.5f;
            var dx = tileCenterX - centerX;
            var dy = tileCenterY - centerY;

            if (dx * dx + dy * dy > radiusSq)
                continue;

            sb.Draw(tex!, new Rectangle(
                (int)(tx * _tileSize),
                (int)(ty * _tileSize),
                (int)_tileSize,
                (int)_tileSize), color);
        }
        sb.End();
    }

    // -----------------------------------------------------------------------
    //  Space mode rendering
    // -----------------------------------------------------------------------

    /// <summary>
    /// Renders the space view: black background with star dots, planet discs, and labels.
    /// </summary>
    private void DrawSpaceView(SpriteBatch sb, Vector2 origin)
    {
        DrawStarField(sb, origin);
        DrawSpacePlanets(sb, origin);

        if (_showPlayer)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            DrawPlayerSprite(sb, origin);
            DrawEquippedWeapon(sb, origin);
            sb.End();
        }

        DrawPlanetLabels(sb, origin);
    }

    /// <summary>
    /// Draws a deterministic star field. Each tile has a hash-based chance of containing a star dot.
    /// </summary>
    private void DrawStarField(SpriteBatch sb, Vector2 origin)
    {
        if (_px is null) return;

        var vp = Core.GraphicsDevice.Viewport;
        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;

        var startTileX = (int)MathF.Floor(-origin.X / _tileSize) - 1;
        var startTileY = (int)MathF.Floor(-origin.Y / _tileSize) - 1;
        var endTileX = startTileX + (int)(vp.Width / _tileSize) + 3;
        var endTileY = startTileY + (int)(vp.Height / _tileSize) + 3;

        sb.Begin(samplerState: SamplerState.PointClamp);
        for (var ty = startTileY; ty < endTileY; ty++)
        for (var tx = startTileX; tx < endTileX; tx++)
        {
            var absX = seg.SegX * segSize + tx;
            var absY = seg.SegY * segSize + ty;
            var h = HashStarPosition(absX, absY);
            if (h % 13 != 0) continue;

            var brightness = 0.3f + (h % 100) / 143f;
            var starSize = 1 + (h % 3);
            var offsetX = (h % 7) * (_tileSize / 7f);
            var offsetY = ((h / 7) % 7) * (_tileSize / 7f);

            sb.Draw(_px, new Rectangle(
                (int)(origin.X + tx * _tileSize + offsetX),
                (int)(origin.Y + ty * _tileSize + offsetY),
                starSize, starSize), Color.White * brightness);
        }
        sb.End();
    }

    /// <summary>
    /// Draws planet discs as filled circles of tiles using the wall texture.
    /// Full 3D distance is used for perspective — planets shrink continuously
    /// as the player moves away in any direction.
    /// </summary>
    private void DrawSpacePlanets(SpriteBatch sb, Vector2 origin)
    {
        if (_px is null || _sessionController.Spatial is null) return;

        var spheres = _sessionController.Spatial.FindAllSphereRegions();
        if (spheres.Count == 0) return;

        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerSeg = _world.Player.Position.Segment;
        var (playerAbsX, playerAbsY, playerAbsZ) = _sessionController.GetPlayerAbsolutePosition();
        var vp = Core.GraphicsDevice.Viewport;

        var visMinX = (int)((-origin.X) / _tileSize) - 1;
        var visMinY = (int)((-origin.Y) / _tileSize) - 1;
        var visMaxX = visMinX + (int)(vp.Width / _tileSize) + 3;
        var visMaxY = visMinY + (int)(vp.Height / _tileSize) + 3;

        sb.Begin(samplerState: SamplerState.PointClamp);
        foreach (var (region, sphere) in spheres)
        {
            var sCenterTileX = (float)((sphere.CenterX - playerSeg.SegX) * segSize);
            var sCenterTileY = (float)((sphere.CenterY - playerSeg.SegY) * segSize);

            // 3D perspective: scale apparent radius based on full distance to the planet
            var pdx = sphere.CenterX - playerAbsX;
            var pdy = sphere.CenterY - playerAbsY;
            var pdz = sphere.CenterZ - playerAbsZ;
            var dist3d = (float)Math.Sqrt(pdx * pdx + pdy * pdy + pdz * pdz);
            const float perspectiveScale = 3.0f;
            var distScale = (float)Math.Clamp(perspectiveScale / (perspectiveScale + dist3d), 0.005, 1.0);
            var sRadiusTiles = (float)(sphere.Radius * segSize) * distScale;
            var radiusSq = sRadiusTiles * sRadiusTiles;

            // Skip planets that are too small to see (less than ~1 pixel)
            if (sRadiusTiles * _tileSize < 0.5f) continue;

            var startX = Math.Max((int)MathF.Floor(sCenterTileX - sRadiusTiles), visMinX);
            var startY = Math.Max((int)MathF.Floor(sCenterTileY - sRadiusTiles), visMinY);
            var endX = Math.Min((int)MathF.Ceiling(sCenterTileX + sRadiusTiles), visMaxX);
            var endY = Math.Min((int)MathF.Ceiling(sCenterTileY + sRadiusTiles), visMaxY);

            if (startX > endX || startY > endY) continue;

            // Dim planets that are far away
            var depthBrightness = Math.Max(0.3f, distScale);
            var baseColor = GetPlanetColor(region.Name);
            var color = new Color(
                (int)(baseColor.R * depthBrightness),
                (int)(baseColor.G * depthBrightness),
                (int)(baseColor.B * depthBrightness));
            var tex = _wallTex ?? _px;

            for (var ty = startY; ty <= endY; ty++)
            for (var tx = startX; tx <= endX; tx++)
            {
                var dx = tx + 0.5f - sCenterTileX;
                var dy = ty + 0.5f - sCenterTileY;
                if (dx * dx + dy * dy > radiusSq) continue;

                sb.Draw(tex!, new Rectangle(
                    (int)(origin.X + tx * _tileSize),
                    (int)(origin.Y + ty * _tileSize),
                    (int)_tileSize,
                    (int)_tileSize), color);
            }
        }
        sb.End();
    }

    /// <summary>
    /// Draws planet name labels at their centres, or directional indicators at screen edges
    /// for off-screen planets.
    /// </summary>
    private void DrawPlanetLabels(SpriteBatch sb, Vector2 origin)
    {
        if (_font is null || _sessionController.Spatial is null) return;

        var spheres = _sessionController.Spatial.FindAllSphereRegions();
        if (spheres.Count == 0) return;

        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerSeg = _world.Player.Position.Segment;
        var vp = Core.GraphicsDevice.Viewport;
        var viewCenter = new Vector2(vp.Width * 0.5f, vp.Height * 0.5f);
        var (px, py, pz) = _sessionController.GetPlayerAbsolutePosition();

        sb.Begin(samplerState: SamplerState.PointClamp);
        foreach (var (region, sphere) in spheres)
        {
            var screenX = origin.X + (float)((sphere.CenterX - playerSeg.SegX) * segSize) * _tileSize;
            var screenY = origin.Y + (float)((sphere.CenterY - playerSeg.SegY) * segSize) * _tileSize;

            var ddx = sphere.CenterX - px;
            var ddy = sphere.CenterY - py;
            var ddz = sphere.CenterZ - pz;
            var dist = Math.Sqrt(ddx * ddx + ddy * ddy + ddz * ddz);
            var zArrow = ddz > 0.5 ? " [UP]" : ddz < -0.5 ? " [DN]" : "";
            var fullLabel = $"{region.Name} ({dist:F1}){zArrow}";

            if (screenX >= 0 && screenX < vp.Width && screenY >= 0 && screenY < vp.Height)
            {
                var textSize = _font.MeasureString(fullLabel);
                var pos = new Vector2(screenX - textSize.X * 0.5f, screenY - textSize.Y * 0.5f);
                sb.DrawString(_font, fullLabel, pos + Vector2.One, Color.Black);
                sb.DrawString(_font, fullLabel, pos, Color.White);
            }
            else
            {
                var dir = new Vector2(screenX - viewCenter.X, screenY - viewCenter.Y);
                if (dir.LengthSquared() < 1f) continue;
                dir = Vector2.Normalize(dir);

                var edgeX = Math.Clamp(viewCenter.X + dir.X * (vp.Width * 0.45f), 40, vp.Width - 40);
                var edgeY = Math.Clamp(viewCenter.Y + dir.Y * (vp.Height * 0.45f), 20, vp.Height - 20);

                var pos = new Vector2(edgeX, edgeY);
                sb.DrawString(_font, fullLabel, pos + Vector2.One, Color.Black);
                sb.DrawString(_font, fullLabel, pos, Color.Yellow);

                if (_px is not null)
                {
                    var arrowPos = pos - dir * 15f;
                    sb.Draw(_px, new Rectangle((int)arrowPos.X - 3, (int)arrowPos.Y - 3, 6, 6), Color.Yellow);
                }
            }
        }
        sb.End();
    }

    private static Color GetPlanetColor(string name)
    {
        var hash = name.GetHashCode();
        return new Color(
            80 + Math.Abs(hash % 176),
            80 + Math.Abs((hash >> 8) % 176),
            80 + Math.Abs((hash >> 16) % 176));
    }

    private static int HashStarPosition(long x, long y)
    {
        unchecked
        {
            var h = (int)(x * 374761393L + y * 668265263L + 17);
            h = (h ^ (h >> 13)) * 1103515245;
            h ^= h >> 16;
            return h & 0x7FFFFFFF;
        }
    }

    /// <summary>
    /// Draws large coordinate labels in the centre of the current and visible neighbour segments
    /// so segment transitions are easy to verify visually.
    /// </summary>
    private void DrawSegmentLabels(SpriteBatch sb, Vector2 origin)
    {
        if (_font is null || _sessionController.Spatial is null)
            return;

        var currentSeg = _world.Player.Position.Segment;
        var size = _sessionController.Session.Config.SegmentSizeTiles;
        var segSizePx = size * _tileSize;

        const float labelScale = 3f;

        sb.Begin(samplerState: SamplerState.PointClamp);

        // Draw label for the current segment and all 8 neighbours
        for (var dy = -1; dy <= 1; dy++)
        for (var dx = -1; dx <= 1; dx++)
        {
            var segAddr = currentSeg.Offset(dx, dy, 0);
            var label = $"({segAddr.SegX}, {segAddr.SegY}, {segAddr.SegZ})";
            var textSize = _font.MeasureString(label) * labelScale;

            var centerX = origin.X + (dx * segSizePx) + (segSizePx * 0.5f);
            var centerY = origin.Y + (dy * segSizePx) + (segSizePx * 0.5f);
            var textPos = new Vector2(centerX - textSize.X * 0.5f, centerY - textSize.Y * 0.5f);

            // Shadow
            sb.DrawString(_font, label, textPos + new Vector2(2, 2), Color.Black, 0f, Vector2.Zero, labelScale, SpriteEffects.None, 0f);
            // Text
            var color = (dx == 0 && dy == 0) ? Color.Yellow : Color.White;
            sb.DrawString(_font, label, textPos, color, 0f, Vector2.Zero, labelScale, SpriteEffects.None, 0f);
        }

        sb.End();
    }

    /// <summary>
    /// Draws per-tile coordinate labels. In surface mode, also shows G (grass) / R (rock)
    /// tile type so movement on the sphere is clearly visible.
    /// Toggled with F9.
    /// </summary>
    private void DrawTileCoordinates(SpriteBatch sb, Vector2 origin, DensityMap map)
    {
        if (_font is null)
            return;

        var vp = Core.GraphicsDevice.Viewport;
        var surfaceTiles = _sessionController.SurfaceTileTypes;
        var surfaceMode = _sessionController.IsSurfaceMode;
        var scale = Math.Max(0.35f, _tileSize / 200f);

        // Compute visible tile range to avoid drawing off-screen text
        var startX = Math.Max(0, (int)((-origin.X) / _tileSize));
        var startY = Math.Max(0, (int)((-origin.Y) / _tileSize));
        var endX = Math.Min(map.Width, (int)((vp.Width - origin.X) / _tileSize) + 1);
        var endY = Math.Min(map.Height, (int)((vp.Height - origin.Y) / _tileSize) + 1);

        if (startX >= endX || startY >= endY)
            return;

        sb.Begin(samplerState: SamplerState.PointClamp);

        for (var y = startY; y < endY; y++)
        for (var x = startX; x < endX; x++)
        {
            var solid = map.Sample(x, y) > 0;
            if (solid) continue;

            var pos = new Vector2(
                origin.X + (x * _tileSize) + 2,
                origin.Y + (y * _tileSize) + 2);

            string label;
            Color textColor;

            if (surfaceMode)
            {
                // Show world-space lat/lon so movement is visible in coordinates
                var tileLats = _sessionController.SurfaceTileLat;
                var tileLons = _sessionController.SurfaceTileLon;
                if (tileLats is not null && tileLons is not null
                    && y < tileLats.GetLength(0) && x < tileLats.GetLength(1))
                {
                    var lat = tileLats[y, x];
                    var lon = tileLons[y, x];
                    var type = surfaceTiles is not null && surfaceTiles[y, x] == 1 ? "G" : "R";
                    label = $"{lat:F0},{lon:F0} {type}";
                    textColor = surfaceTiles is not null && surfaceTiles[y, x] == 1 ? Color.LimeGreen : Color.LightGray;
                }
                else
                {
                    label = $"{x},{y}";
                    textColor = Color.LightGray;
                }
            }
            else
            {
                label = $"{x},{y}";
                textColor = Color.LightGray;
            }

            // Shadow then text
            sb.DrawString(_font, label, pos + Vector2.One, Color.Black, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            sb.DrawString(_font, label, pos, textColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        sb.End();
    }

    /// <summary>
    /// Renders 3 transparent depth layers below the current Z slice, showing the sphere
    /// surface curving away. Each layer is a non-overlapping ring of tiles that exist
    /// at the deeper Z level but not at the current one, with decreasing opacity.
    /// Depth direction always goes toward the sphere centre so the rings widen outward.
    /// </summary>
    private void DrawSphereDepthLayers(SpriteBatch sb, Vector2 origin)
    {
        var sphere = _sessionController.FindSphereShape();
        var zSlice = _sessionController.ZSlice;
        if (sphere is null || double.IsNaN(zSlice) || _wallTex is null)
            return;

        var segAddr = _world.Player.Position.Segment;
        var size = _sessionController.Session.Config.SegmentSizeTiles;
        var tileUnit = 1.0 / size;
        var radiusSq = sphere.Radius * sphere.Radius;

        var dzCurrent = zSlice - sphere.CenterZ;
        var currentXYRadiusSq = radiusSq - (dzCurrent * dzCurrent);
        if (currentXYRadiusSq < 0)
            return;

        // Depth steps always go toward the sphere centre in Z
        var depthStep = zSlice >= sphere.CenterZ ? -tileUnit : tileUnit;

        const int depthLayers = 3;
        ReadOnlySpan<float> opacities = [0.6f, 0.35f, 0.15f];

        // Precompute non-overlapping ring boundaries
        Span<double> ringInner = stackalloc double[depthLayers];
        Span<double> ringOuter = stackalloc double[depthLayers];
        var prevBound = currentXYRadiusSq;
        var anyRings = false;

        for (var i = 0; i < depthLayers; i++)
        {
            var depthZ = zSlice + ((i + 1) * depthStep);
            var dz = depthZ - sphere.CenterZ;
            var xyRSq = radiusSq - (dz * dz);

            ringInner[i] = prevBound;
            ringOuter[i] = xyRSq > prevBound ? xyRSq : prevBound;

            if (ringOuter[i] > ringInner[i])
                anyRings = true;

            prevBound = ringOuter[i];
        }

        if (!anyRings)
            return;

        var segSizePx = size * _tileSize;

        sb.Begin(samplerState: SamplerState.PointClamp);

        for (var layer = depthLayers - 1; layer >= 0; layer--)
        {
            if (ringOuter[layer] <= ringInner[layer])
                continue;

            var tint = Color.White * opacities[layer];

            // Current segment
            DrawDepthRing(sb, origin, segAddr, size, tileUnit,
                sphere, ringInner[layer], ringOuter[layer], tint, 0, 0);

            // Neighbor segments
            if (_sessionController.Spatial is not null)
            {
                for (var ndy = -1; ndy <= 1; ndy++)
                for (var ndx = -1; ndx <= 1; ndx++)
                {
                    if (ndx == 0 && ndy == 0) continue;
                    var nAddr = segAddr.Offset(ndx, ndy, 0);
                    var nSeg = _sessionController.Spatial.TryGetSegment(nAddr);
                    if (nSeg?.Content is SegmentContent)
                    {
                        DrawDepthRing(sb, origin, nAddr, size, tileUnit,
                            sphere, ringInner[layer], ringOuter[layer], tint, ndx, ndy);
                    }
                }
            }
        }

        sb.End();
    }

    private void DrawDepthRing(
        SpriteBatch sb, Vector2 origin,
        SegmentAddress segAddr, int size, double tileUnit,
        SphereRegionShape sphere, double innerRadiusSq, double outerRadiusSq,
        Color color, int segDx, int segDy)
    {
        var segSizePx = size * _tileSize;
        var segOriginX = origin.X + (segDx * segSizePx);
        var segOriginY = origin.Y + (segDy * segSizePx);

        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var worldX = segAddr.SegX + (x + 0.5) * tileUnit;
            var worldY = segAddr.SegY + (y + 0.5) * tileUnit;
            var dx = worldX - sphere.CenterX;
            var dy = worldY - sphere.CenterY;
            var distSq = dx * dx + dy * dy;

            // Only render tiles in this ring: inside outer but outside inner
            if (distSq <= innerRadiusSq || distSq > outerRadiusSq)
                continue;

            var r = new Rectangle(
                (int)(segOriginX + (x * _tileSize)),
                (int)(segOriginY + (y * _tileSize)),
                (int)_tileSize,
                (int)_tileSize);

            sb.Draw(_wallTex!, r, color);
        }
    }

    /// <summary>
    /// Draws basic tiles from visible neighbor segments for seamless multi-segment rendering.
    /// Only active when using the spatial engine. Each neighbor is drawn at an offset
    /// of (dx * segmentSize * tileSize, dy * segmentSize * tileSize) from the current origin.
    /// </summary>
    private void DrawNeighborSegments(SpriteBatch sb, Vector2 origin)
    {
        var spatial = _sessionController.Spatial;
        if (spatial is null || _px is null)
            return;

        var currentSeg = _world.Player.Position.Segment;
        var size = _sessionController.Session.Config.SegmentSizeTiles;
        var segSizePx = size * _tileSize;
        var vp = Core.GraphicsDevice.Viewport;
        var rockMode = _sessionController.Session.Layout is null;

        ReadOnlySpan<(int dx, int dy)> directions =
        [
            (-1, -1), (0, -1), (1, -1),
            (-1,  0),          (1,  0),
            (-1,  1), (0,  1), (1,  1)
        ];

        var underground = _sessionController.IsUndergroundMode;

        sb.Begin(samplerState: TileSamplerState);
        foreach (var (dx, dy) in directions)
        {
            var neighborAddr = currentSeg.Offset(dx, dy, 0);
            var neighborSeg = spatial.TryGetSegment(neighborAddr);
            if (neighborSeg?.Content is not SegmentContent neighborContent)
                continue;

            var neighborMap = neighborContent.Map;
            var offsetX = dx * segSizePx;
            var offsetY = dy * segSizePx;

            var neighborOriginX = origin.X + offsetX;
            var neighborOriginY = origin.Y + offsetY;

            // Viewport-cull: compute visible tile range for this neighbor
            var startX = Math.Max(0, (int)((-neighborOriginX) / _tileSize));
            var startY = Math.Max(0, (int)((-neighborOriginY) / _tileSize));
            var endX = Math.Min(neighborMap.Width, (int)((vp.Width - neighborOriginX) / _tileSize) + 1);
            var endY = Math.Min(neighborMap.Height, (int)((vp.Height - neighborOriginY) / _tileSize) + 1);

            if (startX >= endX || startY >= endY)
                continue;

            for (var y = startY; y < endY; y++)
            for (var x = startX; x < endX; x++)
            {
                var density = neighborMap.Sample(x, y);
                var solid = density > 0;

                if (underground)
                {
                    var tileType = neighborMap.SampleType(x, y);
                    if (tileType == VoxelTileType.OutsideSphere)
                        continue;

                    var r = new Rectangle(
                        (int)(neighborOriginX + (x * _tileSize)),
                        (int)(neighborOriginY + (y * _tileSize)),
                        (int)_tileSize,
                        (int)_tileSize);

                    // Game graphics mode: textured tiles instead of debug colours
                    if (_useGameGraphics && _dungeonTextures is not null && _dungeonTextures.IsLoaded)
                    {
                        DrawUndergroundGameTile(sb, neighborMap, x, y, r, tileType, neighborAddr);
                        continue;
                    }

                    // Stairs get a dedicated texture with rotation and subtype tint
                    if (tileType == VoxelTileType.Stairs)
                    {
                        DrawStairTile(sb, r, neighborMap.SampleDirection(x, y), neighborMap.SampleMarker(x, y));
                        continue;
                    }

                    // Stair-related junctions: use the stair texture with the
                    // appropriate subtype tint instead of a flat colour block.
                    if (tileType == VoxelTileType.JunctionEntrance)
                    {
                        DrawStairTile(sb, r, neighborMap.SampleDirection(x, y), (byte)6);
                        continue;
                    }
                    if (tileType == VoxelTileType.JunctionStairs)
                    {
                        DrawStairTile(sb, r, neighborMap.SampleDirection(x, y), neighborMap.SampleMarker(x, y));
                        continue;
                    }
                    if (tileType == VoxelTileType.JunctionRoomStairs)
                    {
                        DrawStairTile(sb, r, neighborMap.SampleDirection(x, y), (byte)7);
                        continue;
                    }

                    var tileColor = tileType switch
                    {
                        VoxelTileType.Rock      => MaterialTileColor(neighborMap, x, y, new Color(80, 80, 80)),
                        VoxelTileType.Floor     => new Color(128, 0, 200),
                        VoxelTileType.Shaft     => new Color(220, 50, 50),
                        VoxelTileType.Room      => new Color(30, 160, 60),
                        VoxelTileType.Corridor  => new Color(100, 180, 220),
                        VoxelTileType.Door      => new Color(100, 180, 220), // same as Corridor
                        VoxelTileType.JunctionCross => new Color(255, 105, 180),
                        VoxelTileType.JunctionT     => new Color(255, 220, 50),
                        VoxelTileType.JunctionRight => new Color(255, 140, 0),
                        VoxelTileType.JunctionLeft  => new Color(0, 0, 139),
                        VoxelTileType.JunctionDeadEnd    => new Color(180, 30, 30),
                        _                       => new Color(50, 50, 50),
                    };
                    sb.Draw(_px, r, tileColor);

                    var nMarker = neighborMap.SampleMarker(x, y);
                    if (nMarker == 1 && _font is not null)
                    {
                        DrawDirectionArrow(sb, r, neighborMap.SampleDirection(x, y));
                    }
                    else if (nMarker >= 2 && nMarker <= 3 && _px is not null)
                    {
                        var mSize = Math.Max(2, (int)(_tileSize * 0.2f));
                        var mRect = new Rectangle(
                            r.X + (r.Width - mSize) / 2,
                            r.Y + (r.Height - mSize) / 2,
                            mSize, mSize);
                        sb.Draw(_px, mRect, nMarker == 2 ? Color.Black : Color.LightGray);
                    }
                    {
                        var jEdgeSides = JunctionConnectedSides(tileType, neighborMap.SampleDirection(x, y));
                        if (jEdgeSides != 0) DrawEdgeLines(sb, r, jEdgeSides);
                    }
                    continue;
                }

                // In rockMode, solid tiles are void (outside sphere) — don't render them
                if (rockMode && solid)
                    continue;

                if (solid && !_showExteriorWalls)
                    continue;
                if (!solid && !_showFloor)
                    continue;

                var rect = new Rectangle(
                    (int)(neighborOriginX + (x * _tileSize)),
                    (int)(neighborOriginY + (y * _tileSize)),
                    (int)_tileSize,
                    (int)_tileSize);

                var tex2 = (solid || rockMode) ? _wallTex : _floorTex;
                if (tex2 is not null)
                    sb.Draw(tex2, rect, Color.White);
                else
                    sb.Draw(_px, rect, solid ? new Color(35, 35, 45) : new Color(15, 15, 20));
            }
        }
        sb.End();
    }

    private void DrawTileLegend(SpriteBatch sb)
    {
        if (_px is null || _font is null) return;

        var vp = Core.GraphicsDevice.Viewport;
        var entries = new (Color Color, string Label)[]
        {
            (new Color(80, 80, 80), "Rock"),
            (new Color(128, 0, 200), "Floor"),
            (new Color(220, 50, 50), "Shaft"),
            (Color.White, "Stairs"),
            (new Color(30, 160, 60), "Room"),
            (new Color(100, 180, 220), "Corridor"),
            (new Color(160, 100, 40), "Door"),
            (new Color(255, 105, 180), "Cross Junction"),
            (new Color(255, 220, 50), "T-Junction"),
            (new Color(255, 140, 0), "Right Turn"),
            (new Color(0, 0, 139), "Left Turn"),
            (new Color(180, 30, 30), "Dead End"),
            (new Color(200, 200, 255), "Stair Junction"),
        };

        const int swatchSize = 14;
        const int padding = 4;
        const float textScale = 0.5f;
        var lineHeight = swatchSize + padding;
        var totalHeight = entries.Length * lineHeight + padding;
        var startY = vp.Height - totalHeight - padding;
        var startX = padding;

        // Background panel
        var maxTextWidth = 0f;
        foreach (var (_, label) in entries)
        {
            var tw = _font.MeasureString(label).X * textScale;
            if (tw > maxTextWidth) maxTextWidth = tw;
        }
        var panelWidth = (int)(swatchSize + padding * 3 + maxTextWidth);

        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.Draw(_px, new Rectangle(startX, startY, panelWidth, totalHeight), Color.Black * 0.6f);

        for (var i = 0; i < entries.Length; i++)
        {
            var (color, label) = entries[i];
            var y = startY + padding + i * lineHeight;

            sb.Draw(_px, new Rectangle(startX + padding, y, swatchSize, swatchSize), color);
            // 1px black outline for swatch
            sb.Draw(_px, new Rectangle(startX + padding, y, swatchSize, 1), Color.Black);
            sb.Draw(_px, new Rectangle(startX + padding, y + swatchSize - 1, swatchSize, 1), Color.Black);
            sb.Draw(_px, new Rectangle(startX + padding, y, 1, swatchSize), Color.Black);
            sb.Draw(_px, new Rectangle(startX + padding + swatchSize - 1, y, 1, swatchSize), Color.Black);

            var textPos = new Vector2(startX + padding + swatchSize + padding, y + (swatchSize - _font.MeasureString(label).Y * textScale) * 0.5f);
            sb.DrawString(_font, label, textPos + Vector2.One, Color.Black * 0.7f,
                0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
            sb.DrawString(_font, label, textPos, Color.White,
                0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
        }
        sb.End();
    }

    private void DrawStructureHoverOutline(SpriteBatch sb, Vector2 origin, DensityMap map)
    {
        if (_px is null || _hoverTile is null) return;

        var (hx, hy) = _hoverTile.Value;
        var hoveredStructureId = map.SampleStructureId(hx, hy);
        if (hoveredStructureId < 0) return;

        const int border = 2;
        sb.Begin(samplerState: SamplerState.PointClamp);

        for (var y = 0; y < map.Height; y++)
        for (var x = 0; x < map.Width; x++)
        {
            if (map.SampleStructureId(x, y) != hoveredStructureId) continue;

            var r = new Rectangle(
                (int)(origin.X + x * _tileSize),
                (int)(origin.Y + y * _tileSize),
                (int)_tileSize,
                (int)_tileSize);

            // Draw black border only on edges that face a non-matching tile
            if (map.SampleStructureId(x, y - 1) != hoveredStructureId)
                sb.Draw(_px, new Rectangle(r.X, r.Y, r.Width, border), Color.Black);
            if (map.SampleStructureId(x, y + 1) != hoveredStructureId)
                sb.Draw(_px, new Rectangle(r.X, r.Bottom - border, r.Width, border), Color.Black);
            if (map.SampleStructureId(x - 1, y) != hoveredStructureId)
                sb.Draw(_px, new Rectangle(r.X, r.Y, border, r.Height), Color.Black);
            if (map.SampleStructureId(x + 1, y) != hoveredStructureId)
                sb.Draw(_px, new Rectangle(r.Right - border, r.Y, border, r.Height), Color.Black);
        }
        sb.End();
    }

    private void DrawDirectionArrow(SpriteBatch sb, Rectangle r, byte direction)
    {
        if (_font is null || direction > 3) return;
        var arrowStr = direction switch
        {
            0 => "N",
            1 => "E",
            2 => "S",
            _ => "W",
        };
        var arrowSize = _font.MeasureString(arrowStr);
        var arrowScale = (_tileSize * 0.4f) / Math.Max(arrowSize.X, arrowSize.Y);
        var scaledSize = arrowSize * arrowScale;
        var arrowPos = new Vector2(
            r.X + (r.Width - scaledSize.X) * 0.5f,
            r.Y + (r.Height - scaledSize.Y) * 0.5f);
        sb.DrawString(_font, arrowStr, arrowPos + Vector2.One, Color.Black * 0.5f,
            0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
        sb.DrawString(_font, arrowStr, arrowPos, Color.White * 0.8f,
            0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
    }

    /// <summary>
    /// Returns the map colour for a tile based on its material, or the fallback colour
    /// if no <see cref="MaterialColorLookup"/> is available or the tile has no material.
    /// </summary>
    private Color MaterialTileColor(DensityMap map, int x, int y, Color fallback)
    {
        if (_materialColors is null)
            return fallback;

        var matId = map.SampleMaterialId(x, y);
        if (matId == default)
            return fallback;

        var packed = _materialColors.GetColor(matId);
        if (packed == _materialColors.DefaultColor)
            return fallback;

        // Packed is ARGB: 0xAARRGGBB
        var a = (byte)((packed >> 24) & 0xFF);
        var r = (byte)((packed >> 16) & 0xFF);
        var g = (byte)((packed >> 8) & 0xFF);
        var b = (byte)(packed & 0xFF);
        return new Color(r, g, b, a);
    }

    /// <summary>
    /// Draws a single underground tile using game graphics (textured mode).
    /// Corridors use per-tile textures from a set assigned to the dungeon level.
    /// Rooms use a single repeating texture per structure (room).
    /// Rock tiles use the world material texture matching the tile's material.
    /// Called inside an active SpriteBatch.Begin/End block.
    /// </summary>
    private void DrawUndergroundGameTile(SpriteBatch sb, DensityMap map, int x, int y, Rectangle r, VoxelTileType tileType, SegmentAddress segAddr)
    {
        var depthLevel = _sessionController.UndergroundDepthLevel;
        var size = _sessionController.Session.Config.SegmentSizeTiles;
        var absX = segAddr.SegX * size + x;
        var absY = segAddr.SegY * size + y;

        switch (tileType)
        {
            case VoxelTileType.Stairs:
            case VoxelTileType.JunctionEntrance:
            case VoxelTileType.JunctionStairs:
            case VoxelTileType.JunctionRoomStairs:
            {
                // Use the dungeon stair texture if available, otherwise fall back to default
                var stairTex = _dungeonTextures!.DungeonStairsTexture ?? _stairsTex;
                if (stairTex is not null)
                {
                    var direction = map.SampleDirection(x, y);
                    var rotation = direction <= 3 ? direction * MathF.PI / 2f : 0f;
                    var center = new Vector2(r.X + r.Width / 2f, r.Y + r.Height / 2f);
                    var texOrigin = new Vector2(stairTex.Width / 2f, stairTex.Height / 2f);
                    var scale = new Vector2(r.Width / (float)stairTex.Width, r.Height / (float)stairTex.Height);
                    sb.Draw(stairTex, center, null, Color.White, rotation, texOrigin, scale, SpriteEffects.None, 0f);
                }
                else if (_px is not null)
                {
                    sb.Draw(_px, r, Color.White);
                }
                break;
            }

            case VoxelTileType.Corridor:
            {
                var tex = _dungeonTextures!.GetCorridorTile(depthLevel, absX, absY);
                if (tex is not null)
                    sb.Draw(tex, r, Color.White);
                else if (_floorTex is not null)
                    sb.Draw(_floorTex, r, Color.White);
                else if (_px is not null)
                    sb.Draw(_px, r, new Color(100, 180, 220));
                break;
            }

            case VoxelTileType.Room:
            {
                var structureId = map.SampleStructureId(x, y);
                var tex = structureId >= 0 ? _dungeonTextures!.GetRoomTile(structureId) : null;
                if (tex is not null)
                    sb.Draw(tex, r, Color.White);
                else if (_floorTex is not null)
                    sb.Draw(_floorTex, r, Color.White);
                else if (_px is not null)
                    sb.Draw(_px, r, new Color(30, 160, 60));
                break;
            }

            case VoxelTileType.Rock:
            {
                var matId = map.SampleMaterialId(x, y);
                var tex = _dungeonTextures!.GetMaterialTexture(matId);
                if (tex is not null)
                    sb.Draw(tex, r, Color.White);
                else
                {
                    var fallbackTex = _dungeonTextures.DefaultRockTexture ?? _wallTex;
                    if (fallbackTex is not null)
                        sb.Draw(fallbackTex, r, Color.White);
                    else if (_px is not null)
                        sb.Draw(_px, r, new Color(80, 80, 80));
                }
                break;
            }

            case VoxelTileType.Door:
            {
                // Door tile renders as corridor floor — the door object sprite
                // is drawn separately by DrawDoorInstances.
                var tex = _dungeonTextures!.GetCorridorTile(depthLevel, absX, absY);
                if (tex is not null)
                    sb.Draw(tex, r, Color.White);
                else if (_floorTex is not null)
                    sb.Draw(_floorTex, r, Color.White);
                else if (_px is not null)
                    sb.Draw(_px, r, new Color(100, 180, 220));
                break;
            }

            case VoxelTileType.Shaft:
            {
                // Use corridor texture with a red tint overlay
                var tex = _dungeonTextures!.GetCorridorTile(depthLevel, absX, absY);
                if (tex is not null)
                {
                    sb.Draw(tex, r, Color.White);
                    if (_px is not null)
                        sb.Draw(_px, r, new Color(220, 50, 50, 80));
                }
                else if (_px is not null)
                    sb.Draw(_px, r, new Color(220, 50, 50));

                // Draw down arrow
                if (_font is not null)
                {
                    var arrow = "v";
                    var arrowSize = _font.MeasureString(arrow);
                    var arrowScale = (_tileSize * 0.5f) / Math.Max(arrowSize.X, arrowSize.Y);
                    var scaledSize = arrowSize * arrowScale;
                    var arrowPos = new Vector2(
                        r.X + (r.Width - scaledSize.X) * 0.5f,
                        r.Y + (r.Height - scaledSize.Y) * 0.5f);
                    sb.DrawString(_font, arrow, arrowPos + Vector2.One, Color.Black * 0.5f,
                        0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
                    sb.DrawString(_font, arrow, arrowPos, Color.White * 0.7f,
                        0f, Vector2.Zero, arrowScale, SpriteEffects.None, 0f);
                }
                break;
            }

            case VoxelTileType.Floor:
            {
                // Generic dug-out floor — use corridor texture as general floor
                var tex = _dungeonTextures!.GetCorridorTile(depthLevel, absX, absY) ?? _floorTex;
                if (tex is not null)
                    sb.Draw(tex, r, Color.White);
                else if (_px is not null)
                    sb.Draw(_px, r, new Color(128, 0, 200));
                break;
            }

            // Junction types: use corridor texture with subtle tinted overlay
            case VoxelTileType.JunctionCross:
            case VoxelTileType.JunctionT:
            case VoxelTileType.JunctionRight:
            case VoxelTileType.JunctionLeft:
            case VoxelTileType.JunctionDeadEnd:
            {
                var tex = _dungeonTextures!.GetCorridorTile(depthLevel, absX, absY);
                if (tex is not null)
                    sb.Draw(tex, r, Color.White);
                else if (_floorTex is not null)
                    sb.Draw(_floorTex, r, Color.White);
                else if (_px is not null)
                    sb.Draw(_px, r, new Color(100, 180, 220));
                break;
            }

            default:
            {
                if (_wallTex is not null)
                    sb.Draw(_wallTex, r, Color.White);
                else if (_px is not null)
                    sb.Draw(_px, r, new Color(50, 50, 50));
                break;
            }
        }
    }

    /// <summary>
    /// Draws a stair tile using the Stairs.png image rotated to match the cardinal
    /// direction, with a transparent colour tint based on the stair origin type.
    /// Marker stores the JunctionType ordinal that spawned the stairs:
    /// 4 = CorridorToStairsTop (green), 6 = DungeonEntranceStairs (pink),
    /// 7 = RoomStairs (red), 8 = CorridorToStairsBottom (cyan).
    /// </summary>
    private void DrawStairTile(SpriteBatch sb, Rectangle r, byte direction, byte originMarker)
    {
        var tex = _stairsTex;
        if (tex is null)
        {
            // Fallback: draw a white pixel if Stairs.png failed to load
            if (_px is not null)
                sb.Draw(_px, r, Color.White);
            return;
        }

        // Rotation based on cardinal direction (radians)
        // 0=North(0°), 1=East(90°), 2=South(180°), 3=West(270°)
        var rotation = direction <= 3
            ? direction * MathF.PI / 2f
            : 0f;

        var center = new Vector2(r.X + r.Width / 2f, r.Y + r.Height / 2f);
        var texOrigin = new Vector2(tex.Width / 2f, tex.Height / 2f);
        var scale = new Vector2(r.Width / (float)tex.Width, r.Height / (float)tex.Height);

        // Draw the stair image rotated to face the correct direction
        sb.Draw(tex, center, null, Color.White,
            rotation, texOrigin, scale, SpriteEffects.None, 0f);

        // Draw transparent subtype tint overlay using JunctionType ordinals
        if (_px is not null)
        {
            var tintColor = originMarker switch
            {
                4 => new Color(0, 200, 0, 100),     // CorridorToStairsTop ? green
                6 => new Color(255, 105, 180, 100),  // DungeonEntranceStairs ? pink
                7 => new Color(255, 0, 0, 100),      // RoomStairs ? red
                8 => new Color(0, 200, 200, 100),    // CorridorToStairsBottom ? cyan
                _ => new Color(255, 255, 255, 60),   // Unknown ? faint white
            };
            sb.Draw(_px, r, tintColor);
        }

        // Direction letter (N/E/S/W) centred on the tile
        DrawDirectionArrow(sb, r, direction);

        // Blue edge lines on both the descent and ascent sides
        if (direction <= 3)
        {
            var sides = (1 << direction) | (1 << ((direction + 2) % 4));
            DrawEdgeLines(sb, r, sides);
        }
    }

    /// <summary>
    /// Draws a 2-pixel blue line along each edge flagged in <paramref name="sidesMask"/>
    /// (bit 0=North, bit 1=East, bit 2=South, bit 3=West). Lines stay within tile bounds.
    /// </summary>
    private void DrawEdgeLines(SpriteBatch sb, Rectangle r, int sidesMask)
    {
        if (_px is null || sidesMask == 0) return;
        const int t = 2;
        var c = new Color(0, 80, 255);
        if ((sidesMask & 1) != 0) sb.Draw(_px, new Rectangle(r.X,         r.Y,          r.Width, t),       c); // North
        if ((sidesMask & 2) != 0) sb.Draw(_px, new Rectangle(r.Right - t, r.Y,          t,       r.Height), c); // East
        if ((sidesMask & 4) != 0) sb.Draw(_px, new Rectangle(r.X,         r.Bottom - t, r.Width, t),       c); // South
        if ((sidesMask & 8) != 0) sb.Draw(_px, new Rectangle(r.X,         r.Y,          t,       r.Height), c); // West
    }

    /// <summary>
    /// Returns a bitmask of connected sides for a junction tile based on its type and
    /// the incoming direction (bit 0=N, bit 1=E, bit 2=S, bit 3=W).
    /// Includes the incoming side plus all exits produced by the junction logic.
    /// </summary>
    private static int JunctionConnectedSides(VoxelTileType tileType, byte incomingDir)
    {
        if (incomingDir > 3) return 0;
        var inc = 1 << incomingDir;
        var fwd = 1 << ((incomingDir + 2) % 4);
        var rgt = 1 << ((incomingDir + 1) % 4);
        var lft = 1 << ((incomingDir + 3) % 4);
        return tileType switch
        {
            VoxelTileType.JunctionCross      => inc | fwd | rgt | lft,
            VoxelTileType.JunctionT          => inc | rgt | lft,
            VoxelTileType.JunctionRight      => inc | rgt,
            VoxelTileType.JunctionLeft       => inc | lft,
            VoxelTileType.JunctionDeadEnd    => inc,
            VoxelTileType.JunctionEntrance   => inc | fwd,
            VoxelTileType.JunctionStairs     => inc,
            VoxelTileType.JunctionRoomStairs => inc,
            _ => 0,
        };
    }

    private void DrawStructureInfoPanel(SpriteBatch sb, DensityMap map)
    {
        if (_px is null || _font is null || _hoverTile is null) return;

        var (hx, hy) = _hoverTile.Value;
        var structureId = map.SampleStructureId(hx, hy);
        var digState = _sessionController.CurrentDigState;
        var tileType = (VoxelTileType)map.SampleType(hx, hy);

        // Nothing to show for outside-sphere or rock with no structure
        if (tileType == VoxelTileType.OutsideSphere) return;

        var info = structureId >= 0 && digState is not null
            ? digState.GetStructureInfo(structureId)
            : null;

        const float textScale = 0.5f;
        const int padding = 6;
        const int panelX = 10;
        const int panelStartY = 70; // below title and help text

        var lines = new List<(string Text, Color Color)>();

        // ?? Structure section ??
        if (info is not null)
        {
            lines.Add(($"--- {info.Kind} ---", Color.Yellow));
            foreach (var (label, value) in info.Properties)
                lines.Add(($"{label}: {value}", Color.White));
        }

        // ?? Tile section ??
        lines.Add(("--- Tile ---", Color.Cyan));
        lines.Add(($"Type: {tileType}", Color.White));

        var tileColorName = tileType switch
        {
            VoxelTileType.Rock => "Grey",
            VoxelTileType.Floor => "Purple",
            VoxelTileType.Shaft => "Red",
            VoxelTileType.Stairs => "Stairs (image)",
            VoxelTileType.Room => "Green",
            VoxelTileType.Corridor => "Blue",
            VoxelTileType.Door => "Doorway (Blue)",
            VoxelTileType.JunctionCross => "Pink",
            VoxelTileType.JunctionT => "Yellow",
            VoxelTileType.JunctionRight => "Orange",
            VoxelTileType.JunctionLeft => "Dark Blue",
            VoxelTileType.JunctionDeadEnd => "Dark Red",
            VoxelTileType.JunctionEntrance => "White",
            VoxelTileType.JunctionStairs => "Light Blue",
            VoxelTileType.JunctionRoomStairs => "Light Blue",
            _ => "None",
        };
        lines.Add(($"Texture: {tileColorName}", Color.White));

        // Compute absolute location
        var seg = _world.Player.Position.Segment;
        var size = _world.Map.Width;
        var absX = seg.SegX * size + hx;
        var absY = seg.SegY * size + hy;
        lines.Add(($"Location: ({absX}, {absY})", Color.White));
        lines.Add(($"Level: {_sessionController.UndergroundDepthLevel}", Color.White));

        // Measure panel size
        var lineHeight = (int)(_font.MeasureString("A").Y * textScale) + 2;
        var panelHeight = padding * 2 + lines.Count * lineHeight;
        var maxTextWidth = 0f;
        foreach (var (text, _) in lines)
        {
            var w = _font.MeasureString(text).X * textScale;
            if (w > maxTextWidth) maxTextWidth = w;
        }
        var panelWidth = (int)(maxTextWidth + padding * 2);

        sb.Begin(samplerState: SamplerState.PointClamp);

        // Background
        sb.Draw(_px, new Rectangle(panelX, panelStartY, panelWidth, panelHeight), Color.Black * 0.7f);

        // Lines
        for (var i = 0; i < lines.Count; i++)
        {
            var (text, color) = lines[i];
            var pos = new Vector2(panelX + padding, panelStartY + padding + i * lineHeight);
            sb.DrawString(_font, text, pos + Vector2.One, Color.Black * 0.6f,
                0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
            sb.DrawString(_font, text, pos, color,
                0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
        }

        sb.End();
    }

    private void DrawPlayerSprite(SpriteBatch sb, Vector2 origin)
    {
        var px = origin.X + (_world.Player.X * _tileSize);
        var py = origin.Y + (_world.Player.Y * _tileSize);

        // Smoothly interpolate player scale toward the collision-derived target
        // (grows when stepping on a corpse, shrinks back when stepping off)
        var targetScale = _world.LastCollisionScaleMultiplier;
        var lerpSpeed = 4f * Time.DeltaTime;
        _smoothCorpseScale += (targetScale - _smoothCorpseScale) * System.Math.Clamp(lerpSpeed, 0f, 1f);

        var bodySize = _tileSize * _playerSizeMultiplier * _smoothCorpseScale;
        var centre = new Vector2(px, py);

        // Compute swing rotation for the weapon
        float swingRot = 0f;
        if (_swingActive)
        {
            var t = 1f - (_swingTimer / SwingDuration);
            var halfArc = MathHelper.ToRadians(SwingArcDeg * 0.5f);
            swingRot = MathHelper.Lerp(-halfArc, halfArc, t);
        }

        var weaponTex = GetOrRenderWeaponTexture();

        if (_bodyRenderer is not null && _bodyRenderer.IsLoaded)
        {
            var jumpProgress = _sessionController.IsJumping ? _sessionController.JumpProgress : 0f;
            _bodyRenderer.Draw(sb, centre, bodySize,
                _sessionController.FacingAngle, weaponTex, _weaponDisplayScale,
                swingRot, _px, jumpProgress);
        }
        else
        {
            // Fallback: single texture or orange rect (legacy path)
            var playerRect = new Rectangle(
                (int)(px - bodySize * 0.5f),
                (int)(py - bodySize * 0.5f),
                (int)bodySize, (int)bodySize);

            if (_playerTex is not null)
                sb.Draw(_playerTex, playerRect, Color.White);
            else if (_px is not null)
                sb.Draw(_px, playerRect, Color.Orange);
        }
    }

    /// <summary>
    /// Ensures the cached weapon display texture is up-to-date. Returns the texture
    /// (or null if no weapon is equipped). Invalidates when the weapon entity or
    /// its part count changes (e.g. a part breaks off). The draw scale is locked
    /// to the initial full-weapon bounding box so parts falling off don't resize.
    /// </summary>
    private RenderTarget2D? GetOrRenderWeaponTexture()
    {
        if (_definitionStore is null)
            return null;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return null;

        var weaponId = character.Equipment.GetSlot(EquipmentSlot.MainHand);
        if (weaponId is null)
        {
            _weaponDisplayTex?.Dispose();
            _weaponDisplayTex = null;
            _weaponDisplayCacheId = null;
            _weaponScaleLockedId = null;
            return null;
        }

        var weapon = _characterService.GetItem(weaponId.Value);
        if (weapon is null || weapon.Parts.Count == 0)
        {
            _weaponDisplayTex?.Dispose();
            _weaponDisplayTex = null;
            _weaponDisplayCacheId = null;
            _weaponScaleLockedId = null;
            return null;
        }

        // Check cache validity (same weapon, same part count ? reuse texture)
        if (_weaponDisplayTex is not null
            && _weaponDisplayCacheId == weaponId.Value
            && _weaponDisplayPartCount == weapon.Parts.Count)
        {
            return _weaponDisplayTex;
        }

        // Re-render
        _itemRenderer ??= new Rendering.ItemRenderer(_definitionStore);

        // Only compute scale when a new weapon is equipped (not when parts detach).
        // This keeps the on-screen size stable as parts break off.
        if (_weaponScaleLockedId != weaponId.Value)
        {
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            foreach (var (_, part) in weapon.Parts)
            {
                if (!_definitionStore.TryGetPart(part.DefinitionId, out var pDef))
                    continue;
                var cx = (float)part.Transform.X;
                var cy = (float)part.Transform.Y;
                var pw = (float)(pDef.DefaultWidth * part.Transform.ScaleX);
                var ph = (float)(pDef.DefaultHeight * part.Transform.ScaleY);
                var radius = MathF.Sqrt(pw * pw + ph * ph) / 2f;
                minX = MathF.Min(minX, cx - radius);
                minY = MathF.Min(minY, cy - radius);
                maxX = MathF.Max(maxX, cx + radius);
                maxY = MathF.Max(maxY, cy + radius);
            }

            if (minX < maxX && minY < maxY)
            {
                var boundsMax = MathF.Max(maxX - minX, maxY - minY);
                // Weapon display scale is proportional to actual weapon size.
                // ReferenceWeaponSize (100 canvas units) ? one tile-sized weapon.
                // Bigger weapons look bigger, smaller ones look smaller.
                // Cap to match monster weapon rendering (0.6f) so picking up a
                // monster's weapon does not make it appear much larger on the player.
                const float ReferenceWeaponSize = 100f;
                _weaponDisplayScale = System.Math.Clamp(boundsMax / ReferenceWeaponSize, 0.3f, 0.7f);
            }

            _weaponScaleLockedId = weaponId.Value;
        }

        const int texSize = 128;
        _weaponDisplayTex?.Dispose();
        _weaponDisplayTex = _itemRenderer.RenderItem(weapon, texSize, texSize);
        _weaponDisplayCacheId = weaponId.Value;
        _weaponDisplayPartCount = weapon.Parts.Count;

        return _weaponDisplayTex;
    }

    /// <summary>
    /// Weapon is now drawn as part of the character body in DrawPlayerSprite.
    /// This method is kept as a no-op so all render-path call sites compile.
    /// </summary>
    private void DrawEquippedWeapon(SpriteBatch sb, Vector2 origin)
    {
        // Weapon rendering has moved into CharacterBodyRenderer.Draw(),
        // called from DrawPlayerSprite(). Nothing to do here.
    }

    private void InvalidateWeaponCache()
    {
        _weaponDisplayTex?.Dispose();
        _weaponDisplayTex = null;
        _weaponDisplayCacheId = null;
    }

    private void DrawRemotePlayers(SpriteBatch sb, Vector2 origin)
    {
        foreach (var player in _multiplayer.RemotePlayerStates)
        {
            if (player.PlayerId == _multiplayer.LocalPlayerId)
                continue;

            var remoteRect = new Rectangle(
                (int)(origin.X + (player.X * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                (int)(origin.Y + (player.Y * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                (int)(_tileSize * _playerSizeMultiplier),
                (int)(_tileSize * _playerSizeMultiplier));

            if (_playerTex is not null)
                sb.Draw(_playerTex, remoteRect, Color.LightBlue);
            else if (_px is not null)
                sb.Draw(_px, remoteRect, Color.CornflowerBlue);
        }
    }

    /// <summary>
    /// Draws all visible monsters and corpses at their world-tile positions.
    /// Must be called inside an active <see cref="SpriteBatch.Begin"/> block.
    /// </summary>
    private void DrawMonsters(SpriteBatch sb, Vector2 origin)
    {
        if (_monsterService is null || _monsterRenderer is null)
            return;

        // Monsters only exist underground — don't render them on surface or in space.
        if (!_sessionController.IsUndergroundMode)
            return;

        // Sync ShowBlood flag to renderer
        _monsterRenderer.ShowBlood = _showBlood;

        var bodySize = _tileSize * _playerSizeMultiplier;
        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;

        // Resolve the depth level the same way UpdateMonsters does — using the layout's
        // level index, NOT the raw UndergroundDepthLevel (which is an absolute Z tile, not an index).
        var digState = _sessionController.CurrentDigState;
        if (digState?.DungeonLayout is null) return;
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
        var depthLevel = digState.DungeonLayout.ResolveLevelIndex(playerAbsZ);
        if (depthLevel < 0) return;

        // Draw corpses first (below living monsters)
        foreach (var corpse in _monsterService.Corpses)
        {
            if (corpse.DepthLevel != depthLevel || !corpse.IsActive)
                continue;

            // Convert absolute monster position to tile-local within current segment
            var localX = corpse.X - seg.SegX * segSize;
            var localY = corpse.Y - seg.SegY * segSize;
            var screenPos = new Vector2(
                origin.X + localX * _tileSize,
                origin.Y + localY * _tileSize);

            _monsterRenderer.DrawCorpse(sb, corpse, screenPos, bodySize);

            // Combat debug: show stack level on corpses
            if (_showCombatDebug)
                _monsterRenderer.DrawCorpseDebug(sb, corpse, screenPos, bodySize);
        }

        // Draw dropped weapons from dead monsters
        DrawDroppedWeapons(sb, origin, depthLevel, seg.SegX, seg.SegY, segSize);

        // Draw combat blood splatters (below living monsters, above corpses)
        if (_showBlood)
        {
            foreach (var splatter in _monsterService.BloodSplatters)
            {
                if (splatter.DepthLevel != depthLevel)
                    continue;

                var localX = splatter.X - seg.SegX * segSize;
                var localY = splatter.Y - seg.SegY * segSize;
                var screenPos = new Vector2(
                    origin.X + localX * _tileSize,
                    origin.Y + localY * _tileSize);

                _monsterRenderer.DrawCombatBloodSplatter(sb, splatter, screenPos, _tileSize);
            }
        }

        // Draw living monsters
        foreach (var monster in _monsterService.Monsters)
        {
            if (monster.State != MonsterState.Alive || monster.DepthLevel != depthLevel)
                continue;

            var localX = monster.X - seg.SegX * segSize;
            var localY = monster.Y - seg.SegY * segSize;
            var screenPos = new Vector2(
                origin.X + localX * _tileSize,
                origin.Y + localY * _tileSize);

            _monsterRenderer.DrawMonster(sb, monster, screenPos, bodySize);

            // Combat debug: show AI state above monsters
            if (_showCombatDebug)
                _monsterRenderer.DrawMonsterDebug(sb, monster, screenPos, bodySize);
        }
    }

    /// <summary>
    /// Draws transparent collision shape overlays when <see cref="_showCollisionDebug"/> is on.
    /// Player = green circle, monsters = red, corpses = gray, door panels = blue line segments.
    /// </summary>
    private void DrawCollisionDebug(SpriteBatch sb, Vector2 origin)
    {
        if (!_showCollisionDebug) return;

        var digState = _sessionController.CurrentDigState;
        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var segOffsetX = seg.SegX * segSize;
        var segOffsetY = seg.SegY * segSize;

        sb.Begin(samplerState: SamplerState.PointClamp);

        // ?? Player circle (green, radius 0.35 tiles) ??
        var playerScreenX = origin.X + _world.Player.X * _tileSize;
        var playerScreenY = origin.Y + _world.Player.Y * _tileSize;
        var playerRadiusPx = _world.Player.CollisionRadius * _tileSize;
        sb.DrawCircle(new Vector2(playerScreenX, playerScreenY), playerRadiusPx,
            new Color(0, 255, 0, 120), thickness: 2f, resolution: 24);

        // ?? Monsters & corpses ??
        if (_monsterService is not null && _sessionController.IsUndergroundMode)
        {
            var layout = digState?.DungeonLayout;
            if (layout is not null)
            {
                var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
                var depthLevel = layout.ResolveLevelIndex(playerAbsZ);

                // Corpse circles (gray)
                foreach (var corpse in _monsterService.Corpses)
                {
                    if (corpse.DepthLevel != depthLevel || !corpse.IsActive)
                        continue;
                    var cx = origin.X + (corpse.X - segOffsetX) * _tileSize;
                    var cy = origin.Y + (corpse.Y - segOffsetY) * _tileSize;
                    var cr = corpse.CollisionRadius * _tileSize;
                    sb.DrawCircle(new Vector2(cx, cy), cr,
                        new Color(180, 180, 180, 100), thickness: 2f, resolution: 20);
                }

                // Living monster circles (red)
                foreach (var monster in _monsterService.Monsters)
                {
                    if (monster.State != MonsterState.Alive || monster.DepthLevel != depthLevel)
                        continue;
                    var mx = origin.X + (monster.X - segOffsetX) * _tileSize;
                    var my = origin.Y + (monster.Y - segOffsetY) * _tileSize;
                    var mr = monster.CollisionRadius * _tileSize;
                    sb.DrawCircle(new Vector2(mx, my), mr,
                        new Color(255, 40, 40, 120), thickness: 2f, resolution: 24);
                }
            }
        }

        // ?? Door panel rectangles (blue) — shows visual panel thickness ??
        if (digState is not null && _px is not null)
        {
            foreach (var door in digState.Doors.AllDoors)
            {
                if (door.State == DoorState.Destroyed) continue;

                // Compute hinge position with correct face-normal offset
                var (hx, hy) = DoorSwingCalculator.GetHingePosition(door);
                var (fnx, fny) = DoorSwingCalculator.GetFaceNormal(door.FaceDirection);
                var afnx = MathF.Abs(fnx);
                var afny = MathF.Abs(fny);
                var hingeLocalX = (float)(hx - segOffsetX) + (afnx - fnx) * 0.5f + MathF.Max(0, fny);
                var hingeLocalY = (float)(hy - segOffsetY) + (afny - fny) * 0.5f + MathF.Max(0, -fnx);
                var hingeScreenX = origin.X + hingeLocalX * _tileSize;
                var hingeScreenY = origin.Y + hingeLocalY * _tileSize;

                var rotation = DoorSwingCalculator.GetRenderRotationRadians(door);
                var doorWidthPx = door.Width * _tileSize;
                var doorHeightPx = _tileSize * 0.25f; // visual panel thickness (25% of tile)

                // Draw as rotated filled rectangle centered on panel mid-line
                var destRect = new Rectangle(
                    (int)hingeScreenX, (int)hingeScreenY,
                    (int)doorWidthPx, (int)doorHeightPx);
                sb.Draw(_px, destRect, null, new Color(60, 120, 255, 90), rotation,
                    new Vector2(0f, 0.5f), SpriteEffects.None, 0f);

                // Also draw the collision line segment on top for clarity
                var dirX = MathF.Cos(rotation);
                var dirY = MathF.Sin(rotation);
                var segAx = hingeScreenX;
                var segAy = hingeScreenY;
                var segBx = segAx + dirX * doorWidthPx;
                var segBy = segAy + dirY * doorWidthPx;
                SpriteBatchExt.DrawLine(sb, new Vector2(segAx, segAy), new Vector2(segBx, segBy),
                    new Color(60, 120, 255, 200), thickness: 2f);
            }
        }

        sb.End();
    }

    /// <summary>
    /// Draws LOS debug rays from each alive monster to the player when <see cref="_showLosDebug"/> is on.
    /// Green line = monster CAN see the player, Red line = LOS blocked.
    /// Toggle with Keys.D9.
    /// </summary>
    private void DrawLosDebug(SpriteBatch sb, Vector2 origin)
    {
        if (!_showLosDebug) return;
        if (_monsterService is null || !_sessionController.IsUndergroundMode) return;

        var digState = _sessionController.CurrentDigState;
        if (digState is null) return;

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var segOffsetX = seg.SegX * segSize;
        var segOffsetY = seg.SegY * segSize;
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
        var depthLevel = digState.DungeonLayout?.ResolveLevelIndex(playerAbsZ) ?? -1;

        var playerScreenX = origin.X + _world.Player.X * _tileSize;
        var playerScreenY = origin.Y + _world.Player.Y * _tileSize;
        var playerPos = new Vector2(playerScreenX, playerScreenY);

        // Corpse blocking callback (same as AI uses)
        Func<int, int, bool>? isCorpseBlocking = null;

        sb.Begin(samplerState: SamplerState.PointClamp);

        foreach (var monster in _monsterService.Monsters)
        {
            if (monster.State != MonsterState.Alive || monster.DepthLevel != depthLevel)
                continue;

            var mx = origin.X + (monster.X - segOffsetX) * _tileSize;
            var my = origin.Y + (monster.Y - segOffsetY) * _tileSize;
            var monsterPos = new Vector2(mx, my);

            // Check if this monster can see the player (same logic as AI)
            var canSee = MonsterAI.CanSee(
                monster,
                (float)(segOffsetX + _world.Player.X),
                (float)(segOffsetY + _world.Player.Y),
                monster.VisionRange, monster.VisionArcDegrees,
                digState.Geometry, playerAbsZ,
                isCorpseBlocking, digState.Doors);

            var lineColor = canSee
                ? new Color(0, 255, 0, 100)     // green = can see player
                : new Color(255, 0, 0, 60);     // red = LOS blocked

            SpriteBatchExt.DrawLine(sb, monsterPos, playerPos, lineColor, thickness: 1f);

            // Draw a small circle at the monster end to show vision arc direction
            if (canSee)
            {
                sb.DrawCircle(monsterPos, 4f, new Color(0, 255, 0, 180), thickness: 2f, resolution: 8);
            }
        }

        sb.End();
    }

    private void SetupHud()
    {
        var ui = CreateMenuUi(_forgeAtlas!, fontIndex: 0, renderLayer: HudRenderLayer, backgroundTexturePath: "");
        _hudStage = ui.Stage;
        _hudStage.KeyboardEmulatesGamepad = false;
        var skin = ui.Skin;
        var buttonStyle = ui.ButtonStyle;
        var checkBoxStyle = skin.Get<CheckBoxStyle>();
        var tbStyle = skin.Get<TextButtonStyle>();

        // ===== TOP-LEFT: Title + Help + Back =====
        var topLeft = _hudStage.AddElement(new Table());
        topLeft.SetFillParent(true);
        topLeft.Top().Left().Pad(20);
        topLeft.SetTouchable(Touchable.ChildrenOnly);

        topLeft.Add(new Label("Dungeon", _fontMedStyle).SetFontColor(Color.White)).Left();
        topLeft.Row();
        topLeft.Add(new Label("WASD move, Q/E strafe, R/F depth, Click dig surface/underground, F enter hole, F10 gfx toggle, Esc back", _fontSmallStyle).SetFontColor(Color.LightGray)).Left();

        // ===== TOP-RIGHT: Status Panel =====
        var topRight = _hudStage.AddElement(new Table());
        topRight.SetFillParent(true);
        topRight.Top().Right().Pad(20);
        topRight.SetTouchable(Touchable.ChildrenOnly);

        var statusPanel = new Table();
        _statusPanelTable = statusPanel;
        statusPanel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 180)));
        statusPanel.Pad(12);
        statusPanel.Defaults().Left();

        // --- Gameplay info (always visible) ---
        AddFancyStatusRow(statusPanel, "Mode", out _modeValue);
        AddFancyStatusRow(statusPanel, "Dug", out _digCountValue);

        // --- Resource bars ---
        AddFancyStatusHeader(statusPanel, "Character");

        _staminaBar = new StatusBar(Color.Green, _fontSmallStyle);
        statusPanel.Add(_staminaBar).SetMinWidth(300).SetMinHeight(30).Left();
        statusPanel.Row().SetPadTop(3);

        _lifeforceBar = new StatusBar(Color.CornflowerBlue, _fontSmallStyle);
        statusPanel.Add(_lifeforceBar).SetMinWidth(300).SetMinHeight(30).Left();
        statusPanel.Row().SetPadTop(3);

        _encumbranceBar = new StatusBar(Color.Gray, _fontSmallStyle);
        statusPanel.Add(_encumbranceBar).SetMinWidth(300).SetMinHeight(30).Left();
        statusPanel.Row().SetPadTop(3);

        _essenceBar = new StatusBar(new Color(160, 90, 220), _fontSmallStyle);
        statusPanel.Add(_essenceBar).SetMinWidth(300).SetMinHeight(30).Left();
        statusPanel.Row().SetPadTop(6);

        // --- Weapon condition bars ---
        AddFancyStatusHeader(statusPanel, "Weapon");

        _weaponNameLabel = CreateFancyLabel("");
        statusPanel.Add(_weaponNameLabel).Left();
        statusPanel.Row().SetPadTop(2);

        _weaponOverallBar = new StatusBar(Color.LightGreen, _fontSmallStyle);
        statusPanel.Add(_weaponOverallBar).SetMinWidth(300).SetMinHeight(15).Left();
        statusPanel.Row().SetPadTop(3);

        _weaponPartsContainer = new Table();
        _weaponPartsContainer.Defaults().Left();
        statusPanel.Add(_weaponPartsContainer).Left();
        statusPanel.Row().SetPadTop(3);

        // --- Character Attributes ---
        AddFancyStatusHeader(statusPanel, "Attributes");
        AddFancyStatusRow(statusPanel, "Strength", out _attrStrength);
        AddFancyStatusRow(statusPanel, "Dexterity", out _attrDexterity);
        AddFancyStatusRow(statusPanel, "Intelligence", out _attrIntelligence);
        AddFancyStatusRow(statusPanel, "Crafting", out _attrCraftingSkill);
        AddFancyStatusRow(statusPanel, "Speed", out _attrSpeed);
        AddFancyStatusRow(statusPanel, "Toughness", out _attrToughness);
        AddFancyStatusRow(statusPanel, "Health", out _attrHealth);

        // --- Debug info (hidden by default, toggled with F12) ---
        _debugStatusPanel = new Table();
        _debugStatusPanel.Defaults().Left();
        // Not added to statusPanel initially — added/removed on F12 toggle
        // to collapse layout space when hidden.

        AddStatusHeader(_debugStatusPanel, "Map / Debug");
        AddStatusRow(_debugStatusPanel, "Map Info", out _mapInfoValue, Color.Yellow);
        AddStatusHeader(_debugStatusPanel, "Rendering");
        AddStatusRow(_debugStatusPanel, "F2 - Contours", out _contoursValue);
        AddStatusRow(_debugStatusPanel, "F3 - Mask", out _maskValue);
        AddStatusRow(_debugStatusPanel, "F4 - DistField", out _distFieldValue);
        AddStatusHeader(_debugStatusPanel, "Layers");
        AddStatusRow(_debugStatusPanel, "F5 - Floor", out _floorValue);
        AddStatusRow(_debugStatusPanel, "F6 - IntWalls", out _intWallsValue);
        AddStatusRow(_debugStatusPanel, "F7 - ExtWalls", out _extWallsValue);
        AddStatusRow(_debugStatusPanel, "F8 - Player", out _playerValue);
        AddStatusRow(_debugStatusPanel, "Debug Layer", out _debugLayerValue, Color.LightGray);
        AddStatusRow(_debugStatusPanel, "R/F - Z Slice", out _zSliceValue, Color.Cyan);
        AddStatusRow(_debugStatusPanel, "Segment", out _segmentValue, Color.LightBlue);
        AddStatusRow(_debugStatusPanel, "Nearest Body", out _nearestBodyValue, Color.LightCoral);
        AddStatusHeader(_debugStatusPanel, "Controls");
        AddStatusInfo(_debugStatusPanel, "Click to dig/attack");
        AddStatusInfo(_debugStatusPanel, "R/F - Move up/down");
        AddStatusInfo(_debugStatusPanel, "F (surface) - Enter hole");
        AddStatusInfo(_debugStatusPanel, "R (underground) - Exit");
        AddStatusInfo(_debugStatusPanel, "F10 - Toggle graphics");
        AddStatusInfo(_debugStatusPanel, "F12 - Toggle debug");
        AddStatusInfo(_debugStatusPanel, "Esc - Back to lobby");

        // Debug panel is NOT added to statusPanel initially — F12 toggle handles add/remove.

        topRight.Add(statusPanel);

        // ===== BOTTOM-RIGHT: Back to Lobby =====
        var bottomRight = _hudStage.AddElement(new Table());
        bottomRight.SetFillParent(true);
        bottomRight.Bottom().Right().Pad(20);
        bottomRight.SetTouchable(Touchable.ChildrenOnly);

        _backButton = new AtlasTextButton("Back to Lobby", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        _backButton.OnClicked += _ => _backToDungeonGen();
        bottomRight.Add(_backButton).SetMinWidth(180).SetMinHeight(40);

        // ===== DEBUG WINDOW (hidden by default) =====
        SetupDebugWindow(skin, tbStyle, checkBoxStyle);

        // ===== INVENTORY POPUP (hidden by default, toggled with I key) =====
        _inventoryPopup = new InventoryPopupPanel(
            _characterService,
            _definitionStore,
            _derivedStatsService,
            _fontSmallStyle,
            _fontMedStyle,
            _forgeAtlas,
            (GameSkin)skin);
        _inventoryPopup.AddToStage(_hudStage!);
    }

    private void SetupDebugWindow(Skin skin, TextButtonStyle tbStyle, CheckBoxStyle checkBoxStyle)
    {
        _debugWindowRoot = _hudStage!.AddElement(new Table());
        _debugWindowRoot.SetFillParent(true);
        _debugWindowRoot.Right();
        _debugWindowRoot.SetTouchable(Touchable.ChildrenOnly);
        _debugWindowRoot.SetVisible(false);

        var panel = new Table();
        panel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 200)));
        panel.Pad(8).Top();

        // Button row
        var buttonRow = new Table();
        var copyBtn = new TextButton("Copy", tbStyle);
        copyBtn.OnClicked += _ =>
        {
            try
            {
                System.Windows.Forms.Clipboard.SetText(DebugLog.GetAllText());
                DebugLog.Log("Copied debug log to clipboard.");
            }
            catch (Exception ex)
            {
                DebugLog.Log("Failed to copy debug log to clipboard.", DebugLogSeverity.Error, ex);
            }
        };
        buttonRow.Add(copyBtn).SetPadRight(4);

        _debugInfoCheck = new CheckBox("Info", checkBoxStyle);
        _debugInfoCheck.IsChecked = _showDebugInfo;
        _debugInfoCheck.OnChanged += v => _showDebugInfo = v;
        buttonRow.Add(_debugInfoCheck).SetPadRight(4);

        _debugWarnCheck = new CheckBox("Warn", checkBoxStyle);
        _debugWarnCheck.IsChecked = _showDebugWarnings;
        _debugWarnCheck.OnChanged += v => _showDebugWarnings = v;
        buttonRow.Add(_debugWarnCheck).SetPadRight(4);

        _debugErrorCheck = new CheckBox("Error", checkBoxStyle);
        _debugErrorCheck.IsChecked = _showDebugErrors;
        _debugErrorCheck.OnChanged += v => _showDebugErrors = v;
        buttonRow.Add(_debugErrorCheck).SetPadRight(4);

        var layerUpBtn = new TextButton("Layer Up", tbStyle);
        layerUpBtn.OnClicked += _ =>
        {
            var maxLayer = _sessionController.Session.TotalLayers - 1;
            if (_debugViewLayer < 0)
                _debugViewLayer = GetPlayerLayer();
            _debugViewLayer = Math.Max(0, _debugViewLayer - 1);
            DebugLog.Log($"[DEBUG VIEW] Layer view set to {_debugViewLayer}/{maxLayer}");
        };
        buttonRow.Add(layerUpBtn).SetPadRight(4);

        var layerDownBtn = new TextButton("Layer Down", tbStyle);
        layerDownBtn.OnClicked += _ =>
        {
            var maxLayer = _sessionController.Session.TotalLayers - 1;
            if (_debugViewLayer < 0)
                _debugViewLayer = GetPlayerLayer();
            _debugViewLayer = Math.Min(maxLayer, _debugViewLayer + 1);
            DebugLog.Log($"[DEBUG VIEW] Layer view set to {_debugViewLayer}/{maxLayer}");
        };
        buttonRow.Add(layerDownBtn);

        panel.Add(buttonRow).Left();
        panel.Row().SetPadTop(4);

        _debugCellCheck = new CheckBox("Cell Debug", checkBoxStyle);
        _debugCellCheck.IsChecked = _showCellDebug;
        _debugCellCheck.OnChanged += v => _showCellDebug = v;
        panel.Add(_debugCellCheck).Left();
        panel.Row().SetPadTop(6);

        _debugLayerInfoLabel = new Label("", _fontSmallStyle);
        _debugLayerInfoLabel.SetFontColor(Color.LightGray);
        panel.Add(_debugLayerInfoLabel).Left();
        panel.Row().SetPadTop(6);

        // Debug log labels pool
        var logContainer = new Table();
        logContainer.Top().Left();
        for (var i = 0; i < _debugLogLabels.Length; i++)
        {
            var logLabel = new Label("", _fontSmallStyle);
            logLabel.SetFontScale(0.85f);
            logLabel.SetVisible(false);
            _debugLogLabels[i] = logLabel;
            logContainer.Add(logLabel).Left().SetExpandX().Fill();
            logContainer.Row();
        }

        var scrollPane = new ScrollPane(logContainer, skin);
        panel.Add(scrollPane).Expand().Fill().SetPadTop(4);

        _debugWindowRoot.Add(panel).Width(Screen.Width * 0.2f).SetExpandY().Fill();
    }

    private void AddStatusRow(Table table, string label, out Label valueLabel, Color? color = null)
    {
        var row = new Table();
        row.Add(new Label(label, _fontSmallStyle).SetFontColor(Color.LightGray)).Left().SetPadRight(10);
        valueLabel = new Label("", _fontSmallStyle);
        valueLabel.SetFontColor(color ?? Color.LightGreen);
        row.Add(valueLabel).Left();
        table.Add(row).Left();
        table.Row().SetPadTop(2);
    }

    private void AddStatusHeader(Table table, string text)
    {
        table.Row().SetPadTop(8);
        table.Add(new Label(text, _fontSmallStyle).SetFontColor(Color.White)).Left();
        table.Row().SetPadTop(2);
    }

    private void AddStatusInfo(Table table, string text)
    {
        table.Add(new Label(text, _fontSmallStyle).SetFontColor(Color.LightGray)).Left();
        table.Row().SetPadTop(2);
    }

    /// <summary>
    /// Creates a FancyLabel using the small bitmap font with white text and black shadow.
    /// </summary>
    private FancyLabel CreateFancyLabel(string text)
    {
        var font = _fontSmallStyle.Font ?? Nez.UI.Skin.CreateDefaultSkin().Get<LabelStyle>().Font;
        return new FancyLabel(text, font, Color.White, new Color(0, 0, 0, 180), new Vector2(1, 1));
    }

    /// <summary>
    /// Adds a key-value row using FancyLabel for consistent white bitmap text with drop shadow.
    /// </summary>
    private void AddFancyStatusRow(Table table, string label, out FancyLabel valueLabel)
    {
        var row = new Table();
        row.Add(CreateFancyLabel(label)).Left().SetPadRight(10);
        valueLabel = CreateFancyLabel("");
        row.Add(valueLabel).Left();
        table.Add(row).Left();
        table.Row().SetPadTop(2);
    }

    /// <summary>
    /// Adds a section header using FancyLabel for consistent white bitmap text with drop shadow.
    /// </summary>
    private void AddFancyStatusHeader(Table table, string text)
    {
        table.Row().SetPadTop(8);
        table.Add(CreateFancyLabel(text)).Left();
        table.Row().SetPadTop(2);
    }

    private static void UpdateToggleLabel(Label? label, bool enabled)
    {
        if (label is null) return;
        label.SetText(enabled ? "ON" : "OFF");
        label.SetFontColor(enabled ? Color.LightGreen : Color.Gray);
    }

    private void UpdateHudLabels()
    {
        _mapInfoValue?.SetText($"{_world.Map.Width}x{_world.Map.Height} | {_tileSize:F0}px");
        UpdateToggleLabel(_contoursValue, _useContours);
        UpdateToggleLabel(_maskValue, _useContourMask);
        UpdateToggleLabel(_distFieldValue, _showDistanceField);
        UpdateToggleLabel(_floorValue, _showFloor);
        UpdateToggleLabel(_intWallsValue, _showInteriorWalls);
        UpdateToggleLabel(_extWallsValue, _showExteriorWalls);
        UpdateToggleLabel(_playerValue, _showPlayer);

        var currentLayerDisplay = _debugViewLayer >= 0 ? _debugViewLayer : GetPlayerLayer();
        _debugLayerValue?.SetText($"L{currentLayerDisplay}");

        var zSlice = _sessionController.ZSlice;
        if (_sessionController.IsSpaceMode)
        {
            var (sx, sy, sz) = _sessionController.GetPlayerAbsolutePosition();
            var (vx, vy, vz) = _sessionController.SpaceVelocity;
            var speed = Math.Sqrt(vx * vx + vy * vy + vz * vz);
            _zSliceValue?.SetText($"Space ({sx:F1}, {sy:F1}, {sz:F1}) v={speed:F2}");
        }
        else if (_sessionController.IsSurfaceMode)
        {
            var lat = 90.0 - _sessionController.SphereTheta * (180.0 / Math.PI);
            var lon = _sessionController.SpherePhi * (180.0 / Math.PI);
            var alt = _sessionController.SurfaceAltitude;
            _zSliceValue?.SetText(alt > 0.01 ? $"{lat:F1}N {lon:F1}E Alt:{alt:F1}" : $"{lat:F1}N {lon:F1}E");
        }
        else
        {
            var debugSuffix = _debugZOffset != 0 ? $" [DBG:{_debugZOffset:+0;-0}]" : string.Empty;
            _zSliceValue?.SetText(double.IsNaN(zSlice) ? $"N/A{debugSuffix}" : $"{zSlice:F2}{debugSuffix}");
        }

        var seg = _world.Player.Position.Segment;
        _segmentValue?.SetText($"({seg.SegX}, {seg.SegY}, {seg.SegZ})");

        var nearest = _sessionController.FindNearestSphere();
        if (nearest is { } nb)
            _nearestBodyValue?.SetText($"{nb.Region.Name} ({nb.SurfaceDistance:F1})");
        else
            _nearestBodyValue?.SetText("None");

        // Mode indicator
        var gfxSuffix = _useGameGraphics ? " [GFX]" : " [DBG]";
        if (_sessionController.IsSpaceMode)
            _modeValue?.SetText("Space");
        else if (_sessionController.IsSurfaceMode)
            _modeValue?.SetText("Surface");
        else if (_sessionController.IsUndergroundMode)
            _modeValue?.SetText($"Underground{gfxSuffix}");
        else
            _modeValue?.SetText("Cross-Section");

        // Dig count
        var digState = _sessionController.CurrentDigState;
        _digCountValue?.SetText(digState is not null ? $"{digState.DugCount}" : "-");

        // Stamina display
        UpdateStaminaHud();

        // Lifeforce, Encumbrance, Essence display
        UpdateLifeforceHud();
        UpdateEncumbranceHud();
        UpdateEssenceHud();

        // Weapon condition display
        UpdateWeaponConditionHud();

        // Character attributes display
        UpdateCharacterAttributesHud();

        if (_showDebugWindow)
        {
            var layerInfo = GetDebugLayerInfo();
            _debugLayerInfoLabel?.SetText(string.Join("\n", layerInfo));
            RefreshDebugLog();
        }
    }

    private void RefreshDebugLog()
    {
        var entries = DebugLog.GetSnapshot();
        var maxLabels = _debugLogLabels.Length;

        var filtered = new List<DebugLogEntry>(maxLabels);
        for (var i = entries.Count - 1; i >= 0 && filtered.Count < maxLabels; i--)
        {
            var entry = entries[i];
            if (!IsSeverityVisible(entry.Severity))
                continue;
            filtered.Add(entry);
        }
        filtered.Reverse();

        for (var i = 0; i < maxLabels; i++)
        {
            var label = _debugLogLabels[i];
            if (label is null) continue;

            if (i < filtered.Count)
            {
                var entry = filtered[i];
                label.SetText(entry.ToSingleLineString());
                label.SetFontColor(entry.Severity switch
                {
                    DebugLogSeverity.Error => Color.OrangeRed,
                    DebugLogSeverity.Warning => Color.Khaki,
                    _ => Color.LightGray
                });
                label.SetVisible(true);
            }
            else
            {
                label.SetVisible(false);
            }
        }
    }

    private bool IsSeverityVisible(DebugLogSeverity severity)
    {
        return severity switch
        {
            DebugLogSeverity.Error => _showDebugErrors,
            DebugLogSeverity.Warning => _showDebugWarnings,
            _ => _showDebugInfo
        };
    }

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

        // Initialise monster renderer (load species sprites)
        if (_monsterRenderer is not null && _px is not null)
        {
            _monsterRenderer.Init(_px, _definitionStore, _monsterService?.ItemStorage, _font);
            if (_monsterService is not null)
            {
                foreach (var m in _monsterService.Monsters)
                {
                    if (m.Config is not null)
                        _monsterRenderer.EnsureSpeciesLoaded(m.Config, TryLoadTexture);
                }
            }
        }

        _grassTex ??= TryLoadTexture("Images/Tiles/Grass");
        _snowTex ??= TryLoadTexture("Images/Tiles/tile_snow");
        _stairsTex ??= TryLoadTexture("Images/Tiles/Stairs");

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

        _contentLoaded = true;
    }

    private Texture2D? TryLoadTexture(string assetName)
    {
        try
        {
            return Core.Content.Load<Texture2D>(assetName);
        }
        catch (Exception ex)
        {
            DebugLog.Log($"Failed to load texture '{assetName}': {ex.Message}", DebugLogSeverity.Warning);
            return null;
        }
    }

    private Texture2D? GetPlayerTexture()
    {
        // Used as a simple fallback for remote player rendering
        return TryLoadTexture("Images/Characters/HeadAndShoulders");
    }

    /// <summary>
    /// Renders all active DoorInstance objects in the current dig state with swing rotation.
    /// In debug (non-game-graphics) mode, draws colored rectangles.
    /// In game-graphics mode, draws the door texture rotated around the hinge point.
    /// </summary>
    private void DrawDoorInstances(SpriteBatch sb, Vector2 origin)
    {
        var digState = _sessionController.CurrentDigState;
        if (digState is null) return;

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var absZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
        var segOffsetX = seg.SegX * segSize;
        var segOffsetY = seg.SegY * segSize;

        if (_px is null) return;

        sb.Begin(samplerState: TileSamplerState);
        foreach (var door in digState.Doors.AllDoors)
        {
            // Convert absolute position to screen position
            var localX = (float)(door.AbsX - segOffsetX);
            var localY = (float)(door.AbsY - segOffsetY);
            var screenX = origin.X + localX * _tileSize;
            var screenY = origin.Y + localY * _tileSize;

            // Destroyed doors: draw gray outline in debug mode only (spec 9.6)
            if (door.State == DoorState.Destroyed)
            {
                if (!_useGameGraphics && _px is not null)
                {
                    var r = new Rectangle(
                        (int)screenX, (int)screenY,
                        (int)(_tileSize * door.Width), (int)(_tileSize * 0.25f));
                    var outlineColor = new Color(128, 128, 128, 100); // gray, semi-transparent
                    // Draw outline (top, bottom, left, right edges)
                    sb.Draw(_px, new Rectangle(r.X, r.Y, r.Width, 1), outlineColor);
                    sb.Draw(_px, new Rectangle(r.X, r.Bottom - 1, r.Width, 1), outlineColor);
                    sb.Draw(_px, new Rectangle(r.X, r.Y, 1, r.Height), outlineColor);
                    sb.Draw(_px, new Rectangle(r.Right - 1, r.Y, 1, r.Height), outlineColor);
                }
                continue;
            }

            if (_useGameGraphics && _doorTex is not null)
            {
                // GetHingePosition returns integer tile indices. Two offsets needed:
                //  Depth axis (|fn|=1): (|fn|-fn)*0.5 ? room-side edge of door tile.
                //  Span axis  (fn=0):  max(0,fny) / max(0,-fnx) compensates for South/West
                //   where the closed panel extends in the negative direction.
                var (hingeAbsX, hingeAbsY) = DoorSwingCalculator.GetHingePosition(door);
                var (fnx, fny) = DoorSwingCalculator.GetFaceNormal(door.FaceDirection);
                var afnx = System.Math.Abs(fnx);
                var afny = System.Math.Abs(fny);
                var hingeLocalX = (float)(hingeAbsX - segOffsetX) + (afnx - fnx) * 0.5f + System.Math.Max(0, fny);
                var hingeLocalY = (float)(hingeAbsY - segOffsetY) + (afny - fny) * 0.5f + System.Math.Max(0, -fnx);
                var hingeScreenX = origin.X + hingeLocalX * _tileSize;
                var hingeScreenY = origin.Y + hingeLocalY * _tileSize;

                var rotation = DoorSwingCalculator.GetRenderRotationRadians(door);
                var doorWidthPx = door.Width * _tileSize;
                var doorHeightPx = _tileSize * 0.25f; // 25% of tile — thin panel

                // Offset from hinge to sprite origin — center the thin panel on the hinge line
                var spriteOrigin = new Vector2(0f, _doorTex.Height * 0.5f);
                var destRect = new Rectangle(
                    (int)hingeScreenX, (int)hingeScreenY,
                    (int)doorWidthPx, (int)doorHeightPx);

                sb.Draw(_doorTex, destRect, null, Color.White, rotation, spriteOrigin,
                    SpriteEffects.None, 0f);
            }
            else if (_px is not null)
            {
                // Debug: colored rectangle — thin door panel (25% of tile)
                var debugColor = door.State == DoorState.Open || door.State == DoorState.Opening
                    ? new Color(30, 160, 60)      // green = open
                    : door.IsLocked
                        ? new Color(200, 40, 40)  // red = locked
                        : new Color(160, 100, 40); // brown = closed unlocked

                // Debug: hinge at room-side edge with span-axis compensation.
                var (dhx, dhy) = DoorSwingCalculator.GetHingePosition(door);
                var (dfnx, dfny) = DoorSwingCalculator.GetFaceNormal(door.FaceDirection);
                var adfnx = System.Math.Abs(dfnx);
                var adfny = System.Math.Abs(dfny);
                var dhLocalX = (float)(dhx - segOffsetX) + (adfnx - dfnx) * 0.5f + System.Math.Max(0, dfny);
                var dhLocalY = (float)(dhy - segOffsetY) + (adfny - dfny) * 0.5f + System.Math.Max(0, -dfnx);
                var dhScreenX = origin.X + dhLocalX * _tileSize;
                var dhScreenY = origin.Y + dhLocalY * _tileSize;
                var dRotation = DoorSwingCalculator.GetRenderRotationRadians(door);
                var dWidthPx = door.Width * _tileSize;
                var dHeightPx = _tileSize * 0.25f;
                var dSpriteOrigin = new Vector2(0f, 0.5f); // half of 1px pixel texture
                var dDestRect = new Rectangle(
                    (int)dhScreenX, (int)dhScreenY,
                    (int)dWidthPx, (int)dHeightPx);
                sb.Draw(_px, dDestRect, null, debugColor, dRotation, dSpriteOrigin,
                    SpriteEffects.None, 0f);
            }
        }

        // Green highlight on hovered door panel (indicates it can be right-clicked)
        // Uses sub-tile mouse world position for precise panel proximity detection.
        {
            var mouseWorldX = (Input.CurrentMouseState.X + _cameraPx.X) / _tileSize;
            var mouseWorldY = (Input.CurrentMouseState.Y + _cameraPx.Y) / _tileSize;
            var hoverAbsX = segOffsetX + mouseWorldX;
            var hoverAbsY = segOffsetY + mouseWorldY;
            var hoveredDoor = digState?.Doors.GetDoorNearPoint(hoverAbsX, hoverAbsY, absZ, 0.6f);
            if (hoveredDoor is not null && hoveredDoor.IsAlive && hoveredDoor.State != DoorState.Destroyed && _px is not null)
            {
                var (hhx, hhy) = DoorSwingCalculator.GetHingePosition(hoveredDoor);
                var (hfnx, hfny) = DoorSwingCalculator.GetFaceNormal(hoveredDoor.FaceDirection);
                var ahfnx = System.Math.Abs(hfnx);
                var ahfny = System.Math.Abs(hfny);
                var hlx = (float)(hhx - segOffsetX) + (ahfnx - hfnx) * 0.5f + System.Math.Max(0, hfny);
                var hly = (float)(hhy - segOffsetY) + (ahfny - hfny) * 0.5f + System.Math.Max(0, -hfnx);
                var hsx = origin.X + hlx * _tileSize;
                var hsy = origin.Y + hly * _tileSize;
                var hRot = DoorSwingCalculator.GetRenderRotationRadians(hoveredDoor);
                var hWpx = hoveredDoor.Width * _tileSize;
                var hHpx = _tileSize * 0.25f;
                const int hlBorder = 2;
                var highlightColor = new Color(0, 255, 0, 180);

                // Compute rotated corner offsets from hinge to draw outline edges correctly.
                // The panel rectangle in local space is: (0, -hHpx/2) to (hWpx, +hHpx/2)
                var cosR = MathF.Cos(hRot);
                var sinR = MathF.Sin(hRot);
                var halfH = hHpx * 0.5f;

                // Four corners rotated around the hinge point:
                var tl = new Vector2(hsx - (-halfH) * sinR, hsy + (-halfH) * cosR);
                var tr = new Vector2(hsx + hWpx * cosR - (-halfH) * sinR, hsy + hWpx * sinR + (-halfH) * cosR);
                var br = new Vector2(hsx + hWpx * cosR - halfH * sinR, hsy + hWpx * sinR + halfH * cosR);
                var bl = new Vector2(hsx - halfH * sinR, hsy + halfH * cosR);

                // Draw four edges as lines
                SpriteBatchExt.DrawLine(sb, tl, tr, highlightColor, thickness: hlBorder);
                SpriteBatchExt.DrawLine(sb, tr, br, highlightColor, thickness: hlBorder);
                SpriteBatchExt.DrawLine(sb, br, bl, highlightColor, thickness: hlBorder);
                SpriteBatchExt.DrawLine(sb, bl, tl, highlightColor, thickness: hlBorder);
            }
        }

        sb.End();
    }

    private void DrawDoorOverlays(SpriteBatch sb, Vector2 origin, DepthStencilState? stencilState = null)
    {
        if (_doorTex is null && _doorOpenTex is null)
            return;

        var tileLayer = _sessionController.Session.TileLayer;
        var exposedLayerDepth = _sessionController.Session.ExposedLayerDepth;
        if (tileLayer.Tiles.Count == 0)
            return;

        sb.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilState);
        foreach (var tile in tileLayer.Tiles.Values)
        {
            if (tile.ObjectType != "Door")
                continue;

            var currentExposed = exposedLayerDepth[tile.GridY][tile.GridX];
            if (tile.LayerDepth != currentExposed)
                continue;

            var tex = tile.IsOpen ? _doorOpenTex : _doorTex;
            if (tex is null)
                continue;

            var r = new Rectangle(
                (int)(origin.X + (tile.GridX * _tileSize)),
                (int)(origin.Y + (tile.GridY * _tileSize)),
                (int)_tileSize,
                (int)_tileSize);

            sb.Draw(tex, r, Color.White);
        }
        sb.End();
    }

    private void DrawFloorHoles(SpriteBatch sb, Vector2 origin, DepthStencilState? stencilState = null)
    {
        var tileLayer = _sessionController.Session.TileLayer;
        var exposedLayerDepth = _sessionController.Session.ExposedLayerDepth;
        if (tileLayer.Tiles.Count == 0)
            return;

        var depthState = stencilState ?? DepthStencilState.None;
        sb.Begin(samplerState: SamplerState.PointClamp, depthStencilState: depthState);
        foreach (var tile in tileLayer.Tiles.Values)
        {
            if (tile.ObjectType != "Floor" && tile.ObjectType != "Wall" && tile.ObjectType != "Door" && tile.ObjectType != "BrokenRock")
                continue;

            var currentExposed = exposedLayerDepth[tile.GridY][tile.GridX];
            if (tile.LayerDepth != currentExposed)
                continue;

            if (tile.LayerDepth == 0)
                continue;

            var brightness = MathF.Max(0.15f, 0.6f - (tile.LayerDepth * 0.25f));
            var color = new Color(brightness, brightness, brightness);

            var r = new Rectangle(
                (int)(origin.X + (tile.GridX * _tileSize)),
                (int)(origin.Y + (tile.GridY * _tileSize)),
                (int)_tileSize,
                (int)_tileSize);

            var viewLayer = GetPlayerLayer();
            var isMapLayer = _sessionController.Session.IsMapLayer(tile.LayerDepth);
            if (tile.ObjectType == "BrokenRock")
            {
                var brokenTex = _brokenRockStages[3] ?? _wallTex;
                if (brokenTex is not null)
                    sb.Draw(brokenTex, r, color);
            }
            else if (isMapLayer && tile.ObjectType == "Floor" && tile.LayerDepth == viewLayer)
            {
                var layerVariant = _sessionController.Session.GetLayerTileVariant(tile.LayerDepth);
                var variantTex = _tileVariants[layerVariant] ?? _wallTex;
                if (variantTex is not null)
                    sb.Draw(variantTex, r, color);
            }
            else if (isMapLayer && tile.ObjectType == "Floor")
            {
                var brokenTex = _brokenRockStages[3] ?? _wallTex;
                if (brokenTex is not null)
                    sb.Draw(brokenTex, r, color);
            }
            else if (!isMapLayer && tile.ObjectType == "Floor")
            {
                var brokenTex = _brokenRockStages[3] ?? _wallTex;
                if (brokenTex is not null)
                    sb.Draw(brokenTex, r, color);
            }
            else if (!isMapLayer && tile.ObjectType == "Wall")
            {
                var damageTex = GetRockDamageTexture(tile) ?? _wallTex;
                if (damageTex is not null)
                    sb.Draw(damageTex, r, color);
            }
            else
            {
                if (_wallTex is not null)
                    sb.Draw(_wallTex, r, color);
            }
        }
        sb.End();
    }

    private Texture2D? GetRockDamageTexture(Tile tile)
    {
        if (tile.MaxDurability <= 0)
            return _wallTex;

        var percent = tile.Durability / tile.MaxDurability;
        if (percent <= 0.25f)
            return _brokenRockStages[3] ?? _wallTex;
        if (percent <= 0.5f)
            return _brokenRockStages[2] ?? _wallTex;
        if (percent <= 0.75f)
            return _brokenRockStages[1] ?? _wallTex;
        if (percent <= 0.99f)
            return _brokenRockStages[0] ?? _wallTex;

        return _wallTex;
    }

    private void DrawTileDurability(SpriteBatch sb, Vector2 origin)
    {
        if (_font is null || !_showCellDebug)
            return;

        var tileLayer = _sessionController.Session.TileLayer;
        var map = _world.Map;
        if (tileLayer.Tiles.Count == 0)
            return;

        var targetLayer = _debugViewLayer >= 0 ? _debugViewLayer : GetPlayerLayer();
        var isMapLayer = _sessionController.Session.IsMapLayer(targetLayer);

        const float debugScale = 0.9f;
        var lineHeight = _font.LineSpacing * debugScale;

        sb.Begin();
        for (var y = 0; y < map.Height; y++)
        for (var x = 0; x < map.Width; x++)
        {
            var isWall = true;
            if (isMapLayer && _sessionController.Session.GeneratedLayers[targetLayer])
            {
                var layerMap = _sessionController.Session.LevelMaps[targetLayer];
                if (layerMap is not null)
                    isWall = layerMap.Sample(x, y) > 0f;
            }

            var textColor = isMapLayer
                ? (isWall ? Color.Yellow : Color.LimeGreen)
                : Color.OrangeRed;

            var pos = new Vector2(
                origin.X + (x * _tileSize) + 2,
                origin.Y + (y * _tileSize) + 2);

            sb.DrawString(_font, $"L{targetLayer}", pos, textColor, 0f, Vector2.Zero, debugScale, SpriteEffects.None, 0f);

            if (tileLayer.TryGetTile(x, y, targetLayer, out var tile))
            {
                var durText = $"{tile.Durability:0}";
                sb.DrawString(_font, durText, new Vector2(pos.X, pos.Y + lineHeight), textColor, 0f, Vector2.Zero, debugScale, SpriteEffects.None, 0f);
            }
        }
        sb.End();
    }

    private void DepositMinedMaterial(MineVoxelResult result)
    {
        if (_miningYield is null) return;
        var mat = _miningYield.CreateYield(result);
        if (mat is null) return;
        var stack = MaterialInstanceAdapter.InstanceToStack(mat);
        _characterService.AddMaterialToCurrentCharacter(stack);
    }

    /// <summary>
    /// Resolves the current weapon and computes swing damage + interval.
    /// Returns (damage, interval, hasWeapon). If no weapon is equipped, hasWeapon is false.
    /// </summary>
    private (double Damage, float Interval, bool HasWeapon) ResolveMiningSwing()
    {
        if (_combatDamage is null || _definitionStore is null || _derivedStatsService is null)
        {
            System.Diagnostics.Debug.WriteLine("ResolveMiningSwing: services not initialised");
            return (0, 0.15f, false);
        }

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            System.Diagnostics.Debug.WriteLine("ResolveMiningSwing: no current character");
            return (0, 0.15f, false);
        }

        var weaponId = character.Equipment.GetSlot(EquipmentSlot.MainHand);
        if (weaponId is null)
        {
            System.Diagnostics.Debug.WriteLine("ResolveMiningSwing: no weapon in MainHand slot");
            return (0, 0.15f, false);
        }

        var weapon = _characterService.GetItem(weaponId.Value);
        if (weapon is null)
        {
            System.Diagnostics.Debug.WriteLine($"ResolveMiningSwing: weapon item {weaponId.Value} not found in item storage");
            return (0, 0.15f, false);
        }

        var wielder = character.ToItemsCharacter();
        var damage = _combatDamage.ComputeSwingDamage(weapon, wielder);
        var interval = _combatDamage.ComputeSwingInterval(weapon, wielder);
        System.Diagnostics.Debug.WriteLine($"ResolveMiningSwing: damage={damage:F2} interval={interval:F3}");
        return (damage, interval, true);
    }

    /// <summary>
    /// Computes the attack damage a monster deals based on its equipped weapon (spec 2.15.1).
    /// Falls back to BaseDamage if no weapon is equipped or services are unavailable.
    /// </summary>
    private double ComputeMonsterAttackDamage(MonsterInstance attacker)
    {
        if (_combatDamage is null || _monsterService?.ItemStorage is null)
            return attacker.BaseDamage;

        var weaponId = attacker.Equipment.GetSlot(EquipmentSlot.MainHand);
        if (!weaponId.HasValue)
            return attacker.BaseDamage;

        var weapon = _monsterService.ItemStorage.GetItem(weaponId.Value);
        if (weapon is null)
            return attacker.BaseDamage;

        var wielder = attacker.ToItemsCharacter();
        return _combatDamage.ComputeSwingDamage(weapon, wielder);
    }

    /// <summary>
    /// Regenerates stamina for the current character each frame.
    /// Regen is paused while the dig cooldown is ticking (swing in progress).
    /// </summary>
    private void RegenerateStamina()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null) return;

        // Pause regen during swing cooldown
        if (_digCooldown > 0f) return;

        var regen = Math.Max(0.0, character.StaminaRegenPerSecond) * Time.DeltaTime;
        character.StaminaCurrent = Math.Min(character.StaminaMax, character.StaminaCurrent + regen);
    }

    /// <summary>
    /// Regenerates lifeforce by consuming essence each frame.
    /// Lifeforce only regenerates when the character has Essence remaining.
    /// </summary>
    private void RegenerateLifeforce()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null) return;

        character.RegenerateLifeforceFromEssence(Time.DeltaTime);
    }

    /// <summary>
    /// Computes ore resistance for the material at the given hover tile.
    /// Returns 0 if no material can be resolved (falls back to instant dig).
    /// </summary>
    private double ResolveOreResistance(int tileX, int tileY, bool underground)
    {
        if (_combatDamage is null) return 0;

        var materialId = _sessionController.PeekMaterialAt(tileX, tileY, underground);
        if (materialId == default) return 0;

        return _combatDamage.ComputeOreResistance(materialId);
    }

    /// <summary>Pre-resolved weapon context for a mining swing.</summary>
    private readonly struct SwingContext
    {
        public bool HasWeapon { get; init; }
        public float Interval { get; init; }
        public double FallbackDamage { get; init; }
        public Character? Character { get; init; }
        public ItemInstance? Weapon { get; init; }
        public CharacterInstance? Wielder { get; init; }
    }

    /// <summary>
    /// Resolves weapon/character once per frame so both branches can reuse it.
    /// Falls back to the old <see cref="ResolveMiningSwing"/> path when the
    /// orchestrator is not available.
    /// </summary>
    private SwingContext PrepareSwingContext(bool underground)
    {
        if (_combatDamage is null || _definitionStore is null || _derivedStatsService is null)
            return new SwingContext { HasWeapon = false, Interval = 0.15f };

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return new SwingContext { HasWeapon = false, Interval = 0.15f };

        var weaponId = character.Equipment.GetSlot(EquipmentSlot.MainHand);
        if (weaponId is null)
            return new SwingContext { HasWeapon = false, Interval = 0.15f };

        var weapon = _characterService.GetItem(weaponId.Value);
        if (weapon is null)
            return new SwingContext { HasWeapon = false, Interval = 0.15f };

        var wielder = character.ToItemsCharacter();
        var damage = _combatDamage.ComputeSwingDamage(weapon, wielder);
        var interval = _combatDamage.ComputeSwingInterval(weapon, wielder);

        return new SwingContext
        {
            HasWeapon = true,
            Interval = interval,
            FallbackDamage = damage,
            Character = character,
            Weapon = weapon,
            Wielder = wielder
        };
    }

    /// <summary>
    /// Runs the full orchestrated mining swing if available, otherwise falls
    /// back to the flat damage path. Returns (effectiveDamage, oreResistance).
    /// Also emits floating text for blocked swings, weapon events, and stamina drain.
    /// </summary>
    private (double EffectiveDamage, double OreResistance) ExecuteOrchestratedSwing(
        SwingContext ctx, int tileX, int tileY, bool underground)
    {
        var oreRes = ResolveOreResistance(tileX, tileY, underground);

        // Fall back to the simple path if orchestrator is not wired
        if (_combatOrchestrator is null || ctx.Character is null || ctx.Weapon is null || ctx.Wielder is null)
            return (ctx.FallbackDamage, oreRes);

        var materialId = _sessionController.PeekMaterialAt(tileX, tileY, underground);
        var hardness = _combatDamage?.GetOreHardness(materialId) ?? 1.0;

        var request = new CombatSwingRequest(
            ctx.Wielder,
            ctx.Weapon,
            materialId,
            hardness,
            Tick: Environment.TickCount64);

        var swingResult = _combatOrchestrator.ExecuteSwing(request);

        // --- Write back changes to game-level character and weapon ---
        ctx.Character.StaminaCurrent = swingResult.UpdatedWielder.StaminaCurrent;
        ctx.Character.LifeforceCurrent = swingResult.UpdatedWielder.LifeforceCurrent;

        // Write back updated weapon to the item store
        _characterService.ItemStorage.StoreItem(swingResult.UpdatedWeapon);

        // --- Handle blocked swings ---
        if (!swingResult.Succeeded)
        {
            var blockMsg = swingResult.BlockReason switch
            {
                SwingBlockReason.WeaponBroken => "Weapon broken!",
                SwingBlockReason.HandlingTooLow => "Can't control weapon!",
                SwingBlockReason.InsufficientStamina => "Too exhausted!",
                _ => "Can't swing!"
            };
            ShowSwingFloatingText(blockMsg, Color.OrangeRed);
            return (0, oreRes);
        }

        // Trigger swing animation
        _swingActive = true;
        _swingTimer = SwingDuration;

        // --- Weapon condition feedback ---
        if (swingResult.WeaponBroken)
        {
            ShowSwingFloatingText("Weapon broken!", Color.Red);
            InvalidateWeaponCache();
        }
        else if (swingResult.PartsDetached.Count > 0)
        {
            ShowSwingFloatingText($"Part detached! ({swingResult.PartsDetached.Count})", Color.Orange);
            SpawnDroppedParts(swingResult.DetachedPartSnapshots);
            InvalidateWeaponCache();
        }
        else if (swingResult.WeaponConditionAfter < 0.25 && swingResult.WeaponConditionBefore >= 0.25)
        {
            ShowSwingFloatingText("Weapon critical!", Color.OrangeRed);
        }
        else if (swingResult.WeaponConditionAfter < 0.5 && swingResult.WeaponConditionBefore >= 0.5)
        {
            ShowSwingFloatingText("Weapon damaged", Color.Yellow);
        }

        // --- Event-driven feedback (Phase 7.4) ---
        ProcessSwingEvents(swingResult.Events);

        return (swingResult.EffectiveDamage, oreRes);
    }

    /// <summary>
    /// Processes events from a mining swing result and displays floating text
    /// for notable occurrences (7.4 Mining-Specific Feedback Events).
    /// </summary>
    private void ProcessSwingEvents(IReadOnlyList<IGameEvent> events)
    {
        foreach (var evt in events)
        {
            switch (evt.EventType)
            {
                case "PART_SPENT":
                    ShowSwingFloatingText("Blade dulled!", Color.Orange);
                    break;
                case "ITEM_BROKEN":
                    ShowSwingFloatingText("Weapon broken!", Color.Red);
                    break;
                case "JOINT_FAILED":
                    ShowSwingFloatingText("Part detached!", Color.Orange);
                    break;
                case "INSTABILITY_CRITICAL":
                    ShowSwingFloatingText("Magic unstable!", Color.MediumPurple);
                    break;
                case "INSTABILITY_COLLAPSE":
                    ShowSwingFloatingText("Magic collapsed!", Color.DarkViolet);
                    break;
                case "MAGIC_EXHAUSTED":
                    ShowSwingFloatingText("Magic fading!", Color.MediumPurple);
                    break;
                case "CASCADE_DETACH":
                    ShowSwingFloatingText("Cascade failure!", Color.OrangeRed);
                    break;
            }
        }
    }

    /// <summary>
    /// Shows a floating text message near the centre of the screen for swing feedback.
    /// </summary>
    private void ShowSwingFloatingText(string message, Color color)
    {
        var screenX = Screen.Width * 0.5f;
        var screenY = Screen.Height * 0.35f;
        _floatingTexts.Add(new FloatingText
        {
            Text = message,
            Position = new Vector2(screenX, screenY),
            Lifetime = 1.2f,
            DriftLeft = _floatingTextLeft
        });
        _floatingTextLeft = !_floatingTextLeft;
    }

    /// <summary>
    /// Creates floor drops for detached part snapshots near the player's position.
    /// </summary>
    private void SpawnDroppedParts(IReadOnlyList<DetachedPartSnapshot> snapshots)
    {
        if (snapshots.Count == 0 || _definitionStore is null)
            return;

        _itemRenderer ??= new ItemRenderer(_definitionStore);

        var rng = new System.Random();
        var playerX = (float)_world.Player.X;
        var playerY = (float)_world.Player.Y;

        foreach (var snap in snapshots)
        {
            // Scatter around the player position (within 1-2 tiles)
            var offsetX = (float)(rng.NextDouble() * 2.0 - 1.0) * 1.5f;
            var offsetY = (float)(rng.NextDouble() * 2.0 - 1.0) * 1.5f;

            var rt = _itemRenderer.RenderPart(snap.Part, 48, 48);

            _droppedParts.Add(new DroppedPart
            {
                Part = snap.Part,
                WorldX = playerX + offsetX,
                WorldY = playerY + offsetY,
                Texture = rt
            });
        }
    }

    /// <summary>
    /// Renders dropped parts on the dungeon floor at their world positions.
    /// Called inside an active SpriteBatch.Begin/End block.
    /// </summary>
    private void DrawDroppedParts(SpriteBatch sb, Vector2 origin)
    {
        if (_droppedParts.Count == 0 || _px is null)
            return;

        var dropSize = (int)(_tileSize * 0.5f);
        var halfDrop = dropSize / 2;

        foreach (var drop in _droppedParts)
        {
            var screenX = (int)(origin.X + drop.WorldX * _tileSize) - halfDrop;
            var screenY = (int)(origin.Y + drop.WorldY * _tileSize) - halfDrop;
            var rect = new Rectangle(screenX, screenY, dropSize, dropSize);

            if (drop.Texture is not null)
            {
                sb.Draw(drop.Texture, rect, Color.White);
            }
            else
            {
                sb.Draw(_px, rect, Color.OrangeRed);
            }
        }
    }

    /// <summary>
    /// Renders monster-dropped weapons and keys on the dungeon floor at their world positions.
    /// Called inside an active SpriteBatch.Begin/End block.
    /// </summary>
    private void DrawDroppedWeapons(SpriteBatch sb, Vector2 origin, int depthLevel, long segX, long segY, int segSize)
    {
        if (_monsterService is null || _px is null || _definitionStore is null)
            return;

        var items = _monsterService.DroppedItems;
        if (items.Count == 0)
            return;

        _itemRenderer ??= new Rendering.ItemRenderer(_definitionStore);

        var dropSize = (int)(_tileSize * 0.5f);
        var halfDrop = dropSize / 2;

        foreach (var drop in items)
        {
            if (drop.DepthLevel != depthLevel || !drop.IsActive)
                continue;

            // Get or render the item texture
            if (!_droppedWeaponTextures.TryGetValue(drop.ItemId, out var tex))
            {
                var item = _monsterService.ItemStorage?.GetItem(drop.ItemId);
                if (item is not null)
                {
                    // Check if this is a key item — use Key1/Key2/Key3 images
                    var keyGraphicTag = item.Tags.FirstOrDefault(t => t.StartsWith("KeyGraphic:", StringComparison.OrdinalIgnoreCase));
                    if (keyGraphicTag is not null || item.Tags.Contains("key") || item.Tags.Contains("Key"))
                    {
                        var graphicIndex = 0;
                        if (keyGraphicTag is not null)
                        {
                            var parts = keyGraphicTag.Split(':');
                            if (parts.Length == 2 && int.TryParse(parts[1], out var idx))
                                graphicIndex = idx;
                        }
                        tex = TryLoadTexture($"Images/Dungeon/Items/Keys/Key{graphicIndex + 1}");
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
            var screenX = (int)(origin.X + localX * _tileSize) - halfDrop;
            var screenY = (int)(origin.Y + localY * _tileSize) - halfDrop;
            var rect = new Rectangle(screenX, screenY, dropSize, dropSize);

            if (tex is not null)
            {
                sb.Draw(tex, rect, Color.White);
            }
            else
            {
                // Fallback: orange-red square for unresolvable item
                sb.Draw(_px, rect, Color.OrangeRed);
            }
        }
    }

    /// <summary>
    /// Handles a right-click on or near a door panel: open/close/unlock based on door state and player inventory.
    /// Uses point-vs-panel distance so the player can click the actual visible door panel even when
    /// it has swung away from the doorway tile.
    /// The player must be within interaction range to interact.
    /// Returns true if a door was found and interacted with (to suppress attack on the same click).
    /// </summary>
    private bool TryClickDoor(float worldX, float worldY)
    {
        var digState = _sessionController.CurrentDigState;
        if (digState is null) return false;

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var absZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
        var absX = seg.SegX * segSize + worldX;
        var absY = seg.SegY * segSize + worldY;

        // Find a door panel near the click point using actual panel geometry
        var door = digState.Doors.GetDoorNearPoint(absX, absY, absZ, 0.6f);

        if (door is null || door.State == DoorState.Destroyed) return false;

        // Range check: player must be close enough to the door (? 1.8 tiles)
        var playerAbsX = seg.SegX * segSize + _world.Player.X;
        var playerAbsY = seg.SegY * segSize + _world.Player.Y;
        var dx = playerAbsX - (door.AbsX + 0.5f);
        var dy = playerAbsY - (door.AbsY + 0.5f);
        var distSq = dx * dx + dy * dy;
        if (distSq > 3.24f) // 1.8 tiles squared
            return false;

        if (door.IsLocked)
        {
            // Check inventory for matching key
            if (door.LinkedKeyId is { } keyId)
            {
                var character = _characterService.GetCurrentCharacter();
                var hasKey = character is not null && character.Inventory.Contains(keyId);
                if (hasKey)
                {
                    digState.Doors.UnlockDoor(door.DoorId, keyId);
                    _characterService.RemoveItemFromInventory(keyId);
                    _characterService.ItemStorage!.RemoveItem(keyId);
                    _floatingTexts.Add(new FloatingText
                    {
                        Text = "Door unlocked",
                        Position = new Vector2(Screen.Width * 0.5f, Screen.Height * 0.5f - _tileSize),
                        Lifetime = 1.5f,
                        DriftLeft = false
                    });
                    return true;
                }
                else
                {
                    // No matching key — show locked feedback
                    _floatingTexts.Add(new FloatingText
                    {
                        Text = "Locked, find a key...",
                        Position = new Vector2(Screen.Width * 0.5f, Screen.Height * 0.5f - _tileSize),
                        Lifetime = 1.5f,
                        DriftLeft = false
                    });
                }
            }
            else
            {
                // No linked key — show locked feedback
                _floatingTexts.Add(new FloatingText
                {
                    Text = "Locked, find a key...",
                    Position = new Vector2(Screen.Width * 0.5f, Screen.Height * 0.5f - _tileSize),
                    Lifetime = 1.5f,
                    DriftLeft = false
                });
            }
            return true;
        }

        if (door.State == DoorState.Closed || door.State == DoorState.Closing)
        {
            // For two-way doors starting from closed, set swing direction so the
            // door opens away from the player (same logic as push-to-open).
            if (door.IsTwoWaySwing && door.CurrentAngleDegrees < 0.5f)
            {
                var onFaceSide = DoorSwingCalculator.IsPlayerOnFaceSide(door, playerAbsX, playerAbsY);
                door.SwingDirection = onFaceSide
                    ? DoorSwingDirection.Left
                    : DoorSwingDirection.Right;
            }
            digState.Doors.OpenDoor(door.DoorId);
            _soundService?.PlayAt(GameSoundId.DoorOpen, door.AbsX + 0.5f, door.AbsY + 0.5f);
        }
        else if (door.State == DoorState.Opening)
        {
            // Door is mid-swing (e.g. being pushed) — right-click opens it fully with smooth animation
            digState.Doors.OpenDoor(door.DoorId);
            _soundService?.PlayAt(GameSoundId.DoorOpen, door.AbsX + 0.5f, door.AbsY + 0.5f);
        }
        else if (door.State == DoorState.Open)
        {
            digState.Doors.CloseDoor(door.DoorId);
            _soundService?.PlayAt(GameSoundId.DoorClose, door.AbsX + 0.5f, door.AbsY + 0.5f);
        }

        return true;
    }

    /// <summary>
    /// Deals weapon damage to a door (spec 5.3). Shows floating damage text.
    /// If the door is destroyed, clears door tiles and spawns a material drop.
    /// </summary>
    private void AttackDoor(DoorInstance door, CelestialBodyState digState)
    {
        var swing = ResolveMiningSwing();
        if (!swing.HasWeapon || swing.Damage <= 0)
        {
            ShowNoWeaponMessage();
            return;
        }

        var dealt = door.ApplyDamage(swing.Damage);

        // Sound: weapon impact on door
        _soundService?.PlayAt(GameSoundId.WeaponHit, door.AbsX + 0.5f, door.AbsY + 0.5f);

        _floatingTexts.Add(new FloatingText
        {
            Text = $"-{dealt:F0}",
            Position = new Vector2(Screen.Width * 0.5f, Screen.Height * 0.5f - _tileSize),
            Lifetime = 1.0f,
            DriftLeft = false
        });

        if (door.State == DoorState.Destroyed)
        {
            var materialId = digState.Doors.DestroyDoor(door.DoorId, digState);

            // Yield door material to player inventory (spec 5.2)
            if (materialId.HasValue && _definitionStore is not null)
            {
                try
                {
                    var mat = MaterialInstanceAdapter.CreateRawInstance(
                        materialId.Value, quantity: 1.0, _definitionStore);
                    var stack = MaterialInstanceAdapter.InstanceToStack(mat);
                    _characterService.AddMaterialToCurrentCharacter(stack);
                }
                catch { /* Material definition not found — skip yield */ }
            }

            _floatingTexts.Add(new FloatingText
            {
                Text = "Door destroyed",
                Position = new Vector2(Screen.Width * 0.5f, Screen.Height * 0.5f - _tileSize * 1.5f),
                Lifetime = 1.5f,
                DriftLeft = false
            });
        }
    }

    /// <summary>
    /// Attempts to attack a door at the player's facing tile (left-click melee).
    /// Uses the same range and lookup as push-to-open but applies weapon damage instead.
    /// </summary>
    private bool TryAttackHoveredDoor(double damage)
    {
        if (damage <= 0) return false;

        var digState = _sessionController.CurrentDigState;
        if (digState is null) return false;

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = (float)(seg.SegX * segSize + _world.Player.X);
        var playerAbsY = (float)(seg.SegY * segSize + _world.Player.Y);
        var absZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);

        // Check door at the tile the player is facing
        var facingAbsX = (long)MathF.Floor(playerAbsX) + (long)MathF.Round(MathF.Sin(_sessionController.FacingAngle));
        var facingAbsY = (long)MathF.Floor(playerAbsY) + (long)MathF.Round(-MathF.Cos(_sessionController.FacingAngle));
        var door = digState.Doors.GetDoorAt(facingAbsX, facingAbsY, absZ);

        // Also check current tile
        door ??= digState.Doors.GetDoorAt((long)MathF.Floor(playerAbsX), (long)MathF.Floor(playerAbsY), absZ);

        if (door is null || !door.IsAlive || door.State == DoorState.Destroyed) return false;

        // Range check: player must be close enough (? 1.8 tiles)
        var dx = playerAbsX - (door.AbsX + 0.5f);
        var dy = playerAbsY - (door.AbsY + 0.5f);
        if (dx * dx + dy * dy > 3.24f) return false;

        AttackDoor(door, digState);
        return true;
    }

    /// <summary>
    /// Checks if the right-click position hits a dropped part and picks it up.
    /// Returns true if a part was picked up.
    /// </summary>
    private bool TryPickupDroppedPart(Vector2 canvasClickPos)
    {
        if (_droppedParts.Count == 0 || _definitionStore is null)
            return false;

        const float pickupRadius = 1.2f;

        for (var i = _droppedParts.Count - 1; i >= 0; i--)
        {
            var drop = _droppedParts[i];
            var dx = canvasClickPos.X - drop.WorldX;
            var dy = canvasClickPos.Y - drop.WorldY;
            if (dx * dx + dy * dy > pickupRadius * pickupRadius)
                continue;

            // Create a single-part item from the dropped part and add it to inventory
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
                ShowSwingFloatingText("Picked up part!", Color.LimeGreen);
            }
            else
            {
                ShowSwingFloatingText("Picked up broken part!", Color.LimeGreen);
            }

            drop.Texture?.Dispose();
            _droppedParts.RemoveAt(i);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Checks if the right-click position hits a corpse that is carrying a key.
    /// Transfers the key to the player's inventory and shows "Found Key" floating text.
    /// Returns true if a key was looted.
    /// </summary>
    private bool TryLootCorpseKey(Vector2 localClickPos)
    {
        if (_monsterService is null) return false;

        var seg = _world.Player.Position.Segment;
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
            if (dx * dx + dy * dy > lootRadius * lootRadius)
                continue;

            // Transfer the key to the player's inventory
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
            ShowSwingFloatingText("Found Key", Color.Gold);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Checks if the right-click position hits a monster-dropped weapon and picks it up.
    /// Returns true if a weapon was picked up.
    /// </summary>
    private bool TryPickupDroppedWeapon(Vector2 localClickPos)
    {
        if (_monsterService is null || _monsterService.DroppedItems.Count == 0)
            return false;

        var seg = _world.Player.Position.Segment;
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
            if (dx * dx + dy * dy > pickupRadius * pickupRadius)
                continue;

            // Transfer the item to the player's inventory
            var character = _characterService.GetCurrentCharacter();
            if (character is not null && _monsterService.ItemStorage is not null)
            {
                var item = _monsterService.ItemStorage.GetItem(drop.ItemId);
                if (item is not null)
                {
                    item.OwnerCharacterId = character.Id;
                    _characterService.StoreItemForCurrentCharacter(item);

                    // Show appropriate floating text based on item type
                    if (drop.SourceSpeciesId == "key" || item.Tags.Contains("key"))
                        ShowSwingFloatingText("Picked up key", Color.Gold);
                    else
                        ShowSwingFloatingText($"Picked up {item.Name}!", Color.LimeGreen);
                }
                else
                {
                    ShowSwingFloatingText("Picked up weapon!", Color.LimeGreen);
                }
            }

            // Clean up texture cache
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

    /// <summary>
    /// Updates the stamina bar with current/max values, colour and flash.
    /// </summary>
    private void UpdateStaminaHud()
    {
        if (_staminaBar is null) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _staminaBar.SetValue(0f).SetLabel("Stamina: -");
            return;
        }

        var current = character.StaminaCurrent;
        var max = character.StaminaMax;
        var ratio = max > 0 ? (float)(current / max) : 0f;

        _staminaBar.SetValue(ratio);
        _staminaBar.SetLabel($"Stamina: {current:F0}/{max:F0}");

        var lowStamina = ratio < 0.25f;
        _staminaBar.SetFillColor(lowStamina ? Color.Red : Color.Green);
        _staminaBar.SetFlashing(lowStamina, Color.Red);
    }

    /// <summary>
    /// Updates the lifeforce bar (blue), flashes when below 25%.
    /// </summary>
    private void UpdateLifeforceHud()
    {
        if (_lifeforceBar is null) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _lifeforceBar.SetValue(0f).SetLabel("Lifeforce: -");
            return;
        }

        var current = character.LifeforceCurrent;
        var max = character.LifeforceMax;
        var ratio = max > 0 ? (float)(current / max) : 0f;

        _lifeforceBar.SetValue(ratio);
        _lifeforceBar.SetLabel($"Lifeforce: {current:F0}/{max:F0}");

        var lowLifeforce = ratio < 0.25f;
        _lifeforceBar.SetFlashing(lowLifeforce);
    }

    /// <summary>
    /// Updates the encumbrance bar (grey). Fills up as carry weight increases.
    /// </summary>
    private void UpdateEncumbranceHud()
    {
        if (_encumbranceBar is null) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _encumbranceBar.SetValue(0f).SetLabel("Encumbrance: -");
            return;
        }

        // Carry capacity scales with Strength (5 kg per point)
        character.MaxCarryMass = character.Strength * 5.0;

        // Compute carry mass using the DerivedStatsService for accurate item mass
        var totalMass = 0.0;

        // Equipped + inventory items via DerivedStatsService
        if (_derivedStatsService is not null && _definitionStore is not null)
        {
            var wielder = character.ToItemsCharacter();
            var allItemIds = new List<EntityId>();
            allItemIds.AddRange(character.Equipment.GetAllEquippedIds());
            allItemIds.AddRange(character.Inventory.ItemIds);

            foreach (var itemId in allItemIds.Distinct())
            {
                var item = _characterService.GetItem(itemId);
                if (item is null) continue;
                var stats = _derivedStatsService.ComputeItem(item, wielder, _definitionStore);
                totalMass += stats.TotalMass;
            }
        }

        // Material bag: density × quantity (quantity is already in mass-like units)
        foreach (var stack in character.MaterialBag)
        {
            if (_definitionStore is not null && _definitionStore.TryGetMaterial(stack.MaterialId, out var mDef))
                totalMass += mDef.BaseProps.Density * stack.Quantity;
        }

        character.CurrentCarryMass = totalMass;

        var current = character.CurrentCarryMass;
        var max = character.MaxCarryMass;
        var ratio = max > 0 ? (float)(current / max) : 0f;

        _encumbranceBar.SetValue(ratio);
        _encumbranceBar.SetLabel($"Encumbrance: {current:F1}/{max:F0} kg");
    }

    /// <summary>
    /// Updates the essence bar (purple). Shows accumulated essence pool.
    /// </summary>
    private void UpdateEssenceHud()
    {
        if (_essenceBar is null) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _essenceBar.SetValue(0f).SetLabel("Essence: -");
            return;
        }

        // Essence has no hard cap — use LifeforceMax as a reference scale
        // so a "full" bar means enough essence to fully restore lifeforce.
        var essenceMax = Math.Max(1.0, character.LifeforceMax);
        var ratio = (float)Math.Min(1.0, character.Essence / essenceMax);

        _essenceBar.SetValue(ratio);
        _essenceBar.SetLabel($"Essence: {character.Essence:F1}");
    }

    /// <summary>
    /// Updates the character attributes section below weapon stats.
    /// </summary>
    private void UpdateCharacterAttributesHud()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _attrStrength?.SetText("-");
            _attrDexterity?.SetText("-");
            _attrIntelligence?.SetText("-");
            _attrCraftingSkill?.SetText("-");
            _attrSpeed?.SetText("-");
            _attrToughness?.SetText("-");
            _attrHealth?.SetText("-");
            return;
        }

        _attrStrength?.SetText($"{character.Strength:F0}");
        _attrDexterity?.SetText($"{character.Dexterity:F0}");
        _attrIntelligence?.SetText($"{character.Intelligence:F0}");
        _attrCraftingSkill?.SetText($"{character.CraftingSkill:F1}");

        var currentSpeed = _sessionController.SpeedTilesPerSecond;
        _attrSpeed?.SetText($"{currentSpeed:F1}");

        _attrToughness?.SetText($"{character.SurfaceHardness:F0}");
        _attrHealth?.SetText($"{character.Health:F0}/{character.MaxHealth:F0}");
    }

    /// <summary>
    /// Updates the weapon condition bars: overall + per-part.
    /// Broken parts/weapons flash red.
    /// </summary>
    private void UpdateWeaponConditionHud()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _weaponOverallBar?.SetValue(0f).SetLabel("Overall: -");
            _weaponNameLabel?.SetText("No character");
            ClearWeaponPartBars();
            return;
        }

        var weaponId = character.Equipment.GetSlot(EquipmentSlot.MainHand);
        if (weaponId is null)
        {
            _weaponOverallBar?.SetValue(0f).SetLabel("Overall: -");
            _weaponNameLabel?.SetText("No weapon equipped");
            ClearWeaponPartBars();
            return;
        }

        var weapon = _characterService.GetItem(weaponId.Value);
        if (weapon is null || _derivedStatsService is null || _definitionStore is null)
        {
            _weaponOverallBar?.SetValue(0f).SetLabel("Overall: ?");
            _weaponNameLabel?.SetText("?");
            ClearWeaponPartBars();
            return;
        }

        var stats = _derivedStatsService.ComputeItem(weapon, null, _definitionStore);
        var condition = (float)stats.OverallCondition01;
        var broken = weapon.LifecycleState == ItemLifecycleState.Broken;

        _weaponNameLabel?.SetText(stats.ConditionLabel);

        _weaponOverallBar?.SetValue(condition);
        _weaponOverallBar?.SetLabel($"Overall: {condition:P0}");
        _weaponOverallBar?.SetFillColor(condition switch
        {
            > 0.75f => Color.LightGreen,
            > 0.5f => Color.Yellow,
            > 0.25f => Color.Orange,
            _ => Color.OrangeRed
        });
        _weaponOverallBar?.SetFlashing(broken, Color.Red);

        // Per-part bars
        RebuildWeaponPartBars(weapon);
    }

    /// <summary>
    /// Rebuilds the per-part weapon condition bars to match the current weapon's parts.
    /// </summary>
    private void RebuildWeaponPartBars(ItemInstance weapon)
    {
        if (_weaponPartsContainer is null || _definitionStore is null) return;

        var parts = weapon.Parts.Values.ToList();

        // Only rebuild the UI elements if the part set changed
        var needsRebuild = _weaponPartBars.Count != parts.Count ||
                           _weaponPartBars.Any(b => !weapon.Parts.ContainsKey(b.PartId));

        if (needsRebuild)
        {
            _weaponPartsContainer.ClearChildren();
            _weaponPartBars.Clear();

            foreach (var part in parts)
            {
                var partName = _definitionStore.TryGetPart(part.DefinitionId, out var partDef)
                    ? partDef.DisplayName
                    : part.PartId.ToString()[..8];

                var label = CreateFancyLabel(partName);
                label.SetFontScale(0.85f);
                _weaponPartsContainer.Add(label).Left();
                _weaponPartsContainer.Row().SetPadTop(1);

                var bar = new StatusBar(250f, 12f, Color.LightGreen, _fontSmallStyle);
                bar.SetShowLabel(false);
                _weaponPartsContainer.Add(bar).SetMinWidth(250).SetMinHeight(12).Left();
                _weaponPartsContainer.Row().SetPadTop(2);

                _weaponPartBars.Add((bar, label, part.PartId));
            }
        }

        // Update values
        foreach (var (bar, label, partId) in _weaponPartBars)
        {
            if (!weapon.Parts.TryGetValue(partId, out var part))
            {
                bar.SetValue(0f).SetFillColor(Color.Red).SetFlashing(true, Color.Red);
                continue;
            }

            var durability = (float)part.Durability.Current01;
            var partBroken = durability <= 0.0f;

            bar.SetValue(durability);
            bar.SetFillColor(durability switch
            {
                > 0.75f => Color.LightGreen,
                > 0.5f => Color.Yellow,
                > 0.25f => Color.Orange,
                _ => Color.OrangeRed
            });
            bar.SetFlashing(partBroken, Color.Red);
        }
    }

    /// <summary>
    /// Clears all per-part weapon bars when no weapon is equipped.
    /// </summary>
    private void ClearWeaponPartBars()
    {
        _weaponPartsContainer?.ClearChildren();
        _weaponPartBars.Clear();
    }

    /// <summary>
    /// Spawns a "Need a weapon to mine!" floating text near the centre of the screen,
    /// throttled so it only appears once every 1.5 seconds.
    /// </summary>
    private void ShowNoWeaponMessage()
    {
        if (_noWeaponMessageCooldown > 0f)
            return;

        _noWeaponMessageCooldown = 1.5f;

        // Anchor the message to the middle of the visible area rather than a tile position
        var screenX = Screen.Width * 0.5f;
        var screenY = Screen.Height * 0.4f;
        _floatingTexts.Add(new FloatingText
        {
            Text = "Need a weapon to mine!",
            Position = new Vector2(screenX, screenY),
            Lifetime = 1.5f,
            DriftLeft = false
        });
    }

    /// <summary>
    /// Handles a mine result: spawns floating text and deposits material when the voxel breaks.
    /// </summary>
    private void HandleMineResult(MineVoxelResult result, int tileX, int tileY)
    {
        if (!result.Success) return;

        // Spawn floating HP text
        var screenX = (tileX + 0.5f) * _tileSize - _cameraPx.X;
        var screenY = (tileY + 0.2f) * _tileSize - _cameraPx.Y;
        var hpText = result.VoxelBroken ? "0" : $"{result.RemainingHp:F0}";
        _floatingTexts.Add(new FloatingText
        {
            Text = hpText,
            Position = new Vector2(screenX, screenY),
            Lifetime = 1.0f,
            DriftLeft = _floatingTextLeft
        });
        _floatingTextLeft = !_floatingTextLeft;

        if (result.VoxelBroken)
            DepositMinedMaterial(result);
    }

    /// <summary>
    /// Ticks down floating text lifetimes and removes expired entries.
    /// </summary>
    private void UpdateFloatingTexts()
    {
        var dt = Time.DeltaTime;
        const float driftSpeed = 40f; // pixels per second

        for (var i = _floatingTexts.Count - 1; i >= 0; i--)
        {
            var ft = _floatingTexts[i];
            ft.Lifetime -= dt;
            if (ft.Lifetime <= 0f)
            {
                _floatingTexts.RemoveAt(i);
                continue;
            }

            // Drift horizontally and float upward slightly
            var driftX = ft.DriftLeft ? -driftSpeed * dt : driftSpeed * dt;
            ft.Position += new Vector2(driftX, -20f * dt);
            _floatingTexts[i] = ft;
        }
    }

    /// <summary>
    /// Draws active floating damage text on screen.
    /// </summary>
    private void DrawFloatingTexts(SpriteBatch sb)
    {
        if (_font is null || _floatingTexts.Count == 0)
            return;

        const float textScale = 0.65f;

        sb.Begin(samplerState: SamplerState.PointClamp);
        foreach (var ft in _floatingTexts)
        {
            // Fade out in the last 0.3 seconds
            var alpha = ft.Lifetime < 0.3f ? ft.Lifetime / 0.3f : 1f;
            var color = Color.Yellow * alpha;
            var shadowColor = Color.Black * (alpha * 0.7f);

            sb.DrawString(_font, ft.Text, ft.Position + Vector2.One, shadowColor,
                0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
            sb.DrawString(_font, ft.Text, ft.Position, color,
                0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
        }
        sb.End();
    }

    private void UpdateHoverTile(MouseState mouse)
    {
        var map = _world.Map;
        var worldX = (mouse.X + _cameraPx.X) / _tileSize;
        var worldY = (mouse.Y + _cameraPx.Y) / _tileSize;
        var x = (int)MathF.Floor(worldX);
        var y = (int)MathF.Floor(worldY);

        // Accept tiles within the current segment AND immediate neighbour segments
        // so the player can dig into adjacent segments without crossing first.
        var maxReach = map.Width + map.Width; // one extra segment in each direction
        if (x < -map.Width || y < -map.Height || x >= maxReach || y >= maxReach)
        {
            _hoverTile = null;
            return;
        }

        _hoverTile = (x, y);
    }

    private void DrawAttackFocus(SpriteBatch sb, Vector2 origin, DepthStencilState? stencilState = null)
    {
        if (_px is null || _hoverTile is null)
            return;

        var (x, y) = _hoverTile.Value;
        var r = new Rectangle(
            (int)(origin.X + (x * _tileSize)),
            (int)(origin.Y + (y * _tileSize)),
            (int)_tileSize,
            (int)_tileSize);

        const int border = 2;
        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.Draw(_px, new Rectangle(r.X, r.Y, r.Width, border), Color.Red);
        sb.Draw(_px, new Rectangle(r.X, r.Bottom - border, r.Width, border), Color.Red);
        sb.Draw(_px, new Rectangle(r.X, r.Y, border, r.Height), Color.Red);
        sb.Draw(_px, new Rectangle(r.Right - border, r.Y, border, r.Height), Color.Red);
        sb.End();
    }

    private int GetPlayerLayer()
    {
        return _sessionController.PlayerLayer;
    }

    private void DrawLayerDebugView(SpriteBatch sb, Vector2 origin, int layerDepth)
    {
        var session = _sessionController.Session;
        var maxLayer = session.TotalLayers - 1;
        var clampedLayer = Math.Clamp(layerDepth, 0, maxLayer);

        if (!session.GeneratedLayers[clampedLayer])
            session.GenerateLayer(clampedLayer);

        var map = session.LevelMaps[clampedLayer];
        if (map is null)
            return;

        var isMapLayer = session.IsMapLayer(clampedLayer);
        var layerVariant = session.GetLayerTileVariant(clampedLayer);
        var floorTex = isMapLayer
            ? (_tileVariants[layerVariant] ?? _floorTex ?? _wallTex)
            : (_brokenRockStages[3] ?? _wallTex ?? _floorTex);
        var wallTex = _wallTex ?? _floorTex;

        DrawNeighborSegments(sb, origin);

        sb.Begin(samplerState: SamplerState.PointClamp);
        for (var y = 0; y < map.Height; y++)
        for (var x = 0; x < map.Width; x++)
        {
            var solid = map.Sample(x, y) > 0f;
            var tex = solid ? wallTex : floorTex;
            if (!solid && session.TileLayer.TryGetTile(x, y, clampedLayer, out var overrideTile) && overrideTile.ObjectType == "BrokenRock")
                tex = _brokenRockStages[3] ?? wallTex;
            if (tex is null)
                continue;

            var r = new Rectangle(
                (int)(origin.X + (x * _tileSize)),
                (int)(origin.Y + (y * _tileSize)),
                (int)_tileSize,
                (int)_tileSize);

            sb.Draw(tex, r, Color.White);
        }
        sb.End();
    }

    private List<string> GetDebugLayerInfo()
    {
        var session = _sessionController.Session;
        var maxLayer = session.TotalLayers - 1;
        var currentLayer = _debugViewLayer >= 0 ? _debugViewLayer : GetPlayerLayer();
        var layerVariant = session.GetLayerTileVariant(currentLayer);
        var variantName = session.GetLayerTileVariantName(currentLayer);
        var map = session.LevelMaps[currentLayer];
        var tileCount = map is null ? 0 : map.Width * map.Height;
        var layerType = session.IsMapLayer(currentLayer) ? "Map" : "Rock";

        return new List<string>
        {
            $"View Layer: {currentLayer}/{maxLayer}",
            $"Type: {layerType}",
            $"Texture: {variantName} (#{layerVariant})",
            $"Tiles: {tileCount}"
        };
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

    public override void Unload()
    {
        UnsubscribeSpatialEvents();
        base.Unload();
    }

    /// <summary>
    /// Copies all live monsters and corpses from <see cref="_monsterService"/> into the
    /// current <see cref="CelestialBodyState"/> so they are captured by
    /// <see cref="SaveGameSerializer.ToDocument"/>.
    /// </summary>
    private void PersistMonstersToDigState()
    {
        if (_monsterService is null) return;

        var digState = _sessionController.CurrentDigState;
        if (digState is null) return;

        digState.Monsters.Clear();
        foreach (var m in _monsterService.Monsters)
            digState.Monsters.Add(m);

        digState.Corpses.Clear();
        foreach (var c in _monsterService.Corpses)
            digState.Corpses.Add(c);

        digState.DroppedItems.Clear();
        foreach (var d in _monsterService.DroppedItems)
            digState.DroppedItems.Add(d);
    }

    /// <summary>
    /// Creates key <see cref="ItemInstance"/> objects for each locked door on the given level
    /// and distributes them among live monsters (corpse loot) and floor drops (spec 1.4).
    /// A future third source (furniture/chests) can be added by extending the placement enum.
    /// Called once per level on first visit (not on restore from save).
    /// </summary>
    private void SpawnKeysForLevel(CelestialBodyState digState, SphereDungeonLayout layout, int depthLevel)
    {
        if (_monsterService is null) return;

        var lockedDoors = new List<DoorInstance>();
        foreach (var door in digState.Doors.AllDoors)
        {
            if (!door.IsLocked || !door.LinkedKeyId.HasValue) continue;
            var doorLevel = layout.ResolveLevelIndex(door.AbsZ);
            if (doorLevel == depthLevel)
                lockedDoors.Add(door);
        }

        if (lockedDoors.Count == 0) return;

        // Gather rooms on this level for floor-drop placement
        var levelRooms = new List<SphereDungeonLayout.RoomInfo>();
        foreach (var room in layout.Rooms)
        {
            if (room.LevelIndex == depthLevel)
                levelRooms.Add(room);
        }

        // Gather alive monsters on this level that could carry a key
        var eligibleMonsters = new List<MonsterInstance>();
        foreach (var m in _monsterService.Monsters)
        {
            if (m.DepthLevel == depthLevel && m.State == MonsterState.Alive && !m.CarriedKeyId.HasValue)
                eligibleMonsters.Add(m);
        }

        var rng = new System.Random(depthLevel * 7919 + Environment.TickCount);

        // Track used floor-drop positions so two keys don't land on the same tile
        var usedDropPositions = new HashSet<(int, int)>();

        foreach (var door in lockedDoors)
        {
            var keyId = door.LinkedKeyId!.Value;

            // Skip if this key was already created (e.g. by a previous session that persisted)
            if (_characterService.ItemStorage.GetItem(keyId) is not null)
                continue;

            // Create a minimal key ItemInstance
            var rootPartId = EntityId.New();
            var keyItem = new ItemInstance(
                new SchemaVersion(1),
                new DefinitionVersion("1.0"),
                keyId,
                rootPartId)
            {
                Name = "Dungeon Key",
                LifecycleState = ItemLifecycleState.Finalized
            };
            keyItem.Tags.Add("key");

            // Derive key graphic index from keyId for consistent visuals across save/load
            var keyGraphicIndex = Math.Abs(keyId.Value.GetHashCode()) % 3;
            keyItem.Tags.Add($"KeyGraphic:{keyGraphicIndex}");

            // Random small scale so key weighs 0.1–0.3 kg (iron density 7.8)
            var keyScale = 0.12f + (float)(rng.NextDouble() * 0.07); // 0.12–0.19

            var keyPart = new PartInstance(
                rootPartId,
                new DefinitionId("key"),
                new DefinitionId("mat_iron"),
                mq: 50,
                aq: 50,
                new Transform2D(0, 0, 0, keyScale, keyScale),
                new DurabilityState(1.0),
                new InstabilityState(0));
            keyItem.Parts[rootPartId] = keyPart;

            _characterService.ItemStorage.StoreItem(keyItem);

            // Decide placement: monster (50%), floor drop (50%), furniture (future).
            // If no eligible monsters remain, fall back to floor drop.
            var placeOnMonster = eligibleMonsters.Count > 0 && rng.Next(2) == 0;

            if (placeOnMonster)
            {
                // Assign the key to a random eligible monster
                var idx = rng.Next(eligibleMonsters.Count);
                eligibleMonsters[idx].CarriedKeyId = keyId;
                // Remove so each monster carries at most one key
                eligibleMonsters.RemoveAt(idx);
            }
            else
            {
                // Place as a floor drop in a random room or corridor
                float dropX, dropY;
                if (levelRooms.Count > 0)
                {
                    var room = levelRooms[rng.Next(levelRooms.Count)];
                    var offsetX = rng.Next(-room.RadiusTiles + 1, room.RadiusTiles);
                    var offsetY = rng.Next(-room.RadiusTiles + 1, room.RadiusTiles);
                    dropX = room.CenterAbsX + offsetX;
                    dropY = room.CenterAbsY + offsetY;
                }
                else
                {
                    // Fallback: place near the door itself
                    dropX = door.AbsX + rng.Next(-3, 4);
                    dropY = door.AbsY + rng.Next(-3, 4);
                }

                // Ensure keys don't overlap — nudge if position already taken
                var tileKey = ((int)dropX, (int)dropY);
                var nudgeAttempts = 0;
                while (usedDropPositions.Contains(tileKey) && nudgeAttempts < 20)
                {
                    dropX += rng.Next(-2, 3);
                    dropY += rng.Next(-2, 3);
                    tileKey = ((int)dropX, (int)dropY);
                    nudgeAttempts++;
                }
                usedDropPositions.Add(tileKey);

                _monsterService.LoadDroppedItems(new[]
                {
                    new CoreGameEngine.Monsters.DroppedItemEntity
                    {
                        X = dropX,
                        Y = dropY,
                        DepthLevel = depthLevel,
                        ItemId = keyId,
                        SourceSpeciesId = "key"
                    }
                });
            }
        }
    }

    /// <summary>
    /// If the current dig state contains previously saved monsters, loads them into
    /// <see cref="_monsterService"/> and re-attaches their <see cref="MonsterConfig"/>
    /// reference by matching <see cref="MonsterInstance.SpeciesId"/>.
    /// Returns true if any monsters were restored (so the caller can skip spawning).
    /// </summary>
    private bool RestoreMonstersFromDigState()
    {
        if (_monsterService is null) return false;

        var digState = _sessionController.CurrentDigState;
        if (digState is null) return false;

        if (digState.Monsters.Count == 0 && digState.Corpses.Count == 0 && digState.DroppedItems.Count == 0)
            return false;

        // Re-attach MonsterConfig references and load into service
        var configs = _monsterService.GetConfigBySpecies();
        foreach (var m in digState.Monsters)
        {
            if (configs.TryGetValue(m.SpeciesId, out var cfg))
                m.Config = cfg;
        }

        _monsterService.LoadMonsters(digState.Monsters);
        _monsterService.LoadCorpses(digState.Corpses);
        _monsterService.LoadDroppedItems(digState.DroppedItems);

        // Clear the transient bridge lists so they don't persist into the next save
        // without being refreshed by PersistMonstersToDigState().
        digState.Monsters.Clear();
        digState.Corpses.Clear();
        digState.DroppedItems.Clear();

        return true;
    }

    /// <summary>
    /// Spawns monsters for the current depth level (once) and ticks the monster AI.
    /// Applies attack damage from monsters to the player character and checks for death.
    /// </summary>
    private void UpdateMonsters(float deltaTime)
    {
        if (_monsterService is null) return;

        var digState = _sessionController.CurrentDigState;
        if (digState is null) return;

        var layout = digState.DungeonLayout;
        if (layout is null) return;

        // Compute player's absolute tile position for AI and level resolution
        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = seg.SegX * segSize + _world.Player.X;
        var playerAbsY = seg.SegY * segSize + _world.Player.Y;
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);

        // Resolve the player's Z position to the nearest dungeon level index
        var depthLevel = layout.ResolveLevelIndex(playerAbsZ);
        if (depthLevel < 0) return;

        // Wire entity collision callback for player?monster, player?corpse, and player?door-panel
        var playerStrength = _characterService.GetCurrentCharacter()?.Strength ?? 10.0;
        var segOffsetX = (float)(seg.SegX * segSize);
        var segOffsetY = (float)(seg.SegY * segSize);
        var doorInstances = digState?.Doors.AllDoors;
        _world.EntityCollisionCallback = _monsterService.CreatePlayerCollisionResolver(
            playerStrength, depthLevel, segOffsetX, segOffsetY,
            doorInstances, playerAbsZ);

        // Spawn monsters for this depth level if we haven't already
        if (!_monstersSpawnedForLevel || depthLevel != _lastSpawnedDepthLevel)
        {
            _monstersSpawnedForLevel = true;
            _lastSpawnedDepthLevel = depthLevel;

            // Try restoring previously saved monsters; only spawn fresh ones
            // if nothing was restored (first visit to this level).
            if (!RestoreMonstersFromDigState())
            {
                _monsterService.SpawnForLevel(layout.Rooms, layout.Corridors, depthLevel);

                // Create key items for locked doors on this level (spec 1.4).
                // Keys are placed as floor drops in random rooms on the same level.
                SpawnKeysForLevel(digState, layout, depthLevel);
            }

            // Ensure all species have their sprites loaded
            if (_monsterRenderer is not null)
            {
                foreach (var m in _monsterService.Monsters)
                {
                    if (m.Config is not null)
                        _monsterRenderer.EnsureSpeciesLoaded(m.Config, TryLoadTexture);
                }
            }
        }

        // Tick monster AI
        var attackers = _monsterService.Update(
            (float)playerAbsX, (float)playerAbsY, depthLevel,
            deltaTime,
            digState.Geometry,
            playerAbsZ,
            playerRadius: 0.35f, playerStrength: playerStrength,
            doors: digState.Doors,
            digState: digState);

        // Apply attack damage to player
        if (attackers.Count > 0)
        {
            var character = _characterService.GetCurrentCharacter();
            if (character is not null && character.IsActive)
            {
                foreach (var attacker in attackers)
                {
                    // Use weapon damage from equipped weapon (spec 2.15.1)
                    var damage = ComputeMonsterAttackDamage(attacker);
                    character.ApplyDamage(damage);

                    // Sound: monster swing, weapon impact, player pain
                    _soundService?.PlayAt(GameSoundId.MonsterSwing, attacker.X, attacker.Y);
                    _soundService?.Play(GameSoundId.WeaponHit);
                    _soundService?.Play(GameSoundId.PlayerDamage);

                    // Knockback: push the player away from the attacking monster
                    var kbDirX = (float)(playerAbsX - attacker.X);
                    var kbDirY = (float)(playerAbsY - attacker.Y);
                    var kbDist = MathF.Sqrt(kbDirX * kbDirX + kbDirY * kbDirY);
                    if (kbDist > 0.01f)
                    {
                        var kbX = kbDirX / kbDist * MonsterAI.KnockbackDistance;
                        var kbY = kbDirY / kbDist * MonsterAI.KnockbackDistance;
                        var newPx = _world.Player.X + kbX;
                        var newPy = _world.Player.Y + kbY;
                        if (_world.IsWalkable(newPx, newPy))
                        {
                            _world.Player.X = newPx;
                            _world.Player.Y = newPy;
                        }
                    }

                    // Blood splatter at the player's position
                    _monsterService.AddBloodSplatter((float)playerAbsX, (float)playerAbsY, depthLevel);

                    _floatingTexts.Add(new FloatingText
                    {
                        Text = $"-{damage:F0}",
                        Position = new Vector2(
                            Screen.Width * 0.5f, Screen.Height * 0.5f - _tileSize),
                        Lifetime = 1.2f,
                        DriftLeft = false
                    });
                }

                // Check for player death
                if (character.Health <= 0f)
                {
                    // Mark character as permanently dead and persist
                    character.IsDead = true;
                    _ = _characterService.SaveCurrentCharacterAsync();
                    _characterService.SetCurrentCharacterLocal(null);
                    Core.Scene = new GameOverScene(_backToDungeonGen);
                    return;
                }
            }
        }

        // Update monster renderer animations
        _monsterRenderer?.Update(deltaTime, _monsterService.Monsters);

        // Tick down per-monster swing timers
        foreach (var m in _monsterService.Monsters)
        {
            if (m.SwingTimer > 0f)
            {
                m.SwingTimer -= deltaTime;
                if (m.SwingTimer < 0f)
                    m.SwingTimer = 0f;
            }
        }

        // Monster footstep sounds
        if (_soundService is not null)
        {
            foreach (var m in _monsterService.Monsters)
            {
                if (m.State != MonsterState.Alive) continue;
                if (m.DepthLevel != depthLevel) continue;

                if (m.FootstepAccum >= FootstepDistanceThreshold)
                {
                    m.FootstepAccum -= FootstepDistanceThreshold;
                    _soundService.PlayAt(GameSoundId.MonsterFootstep, m.X, m.Y);
                }
            }
        }
    }

    /// <summary>
    /// Attempts to hit the nearest alive monster within melee range of the player.
    /// Applies weapon damage, knockback, and spawns floating hit text above the monster.
    /// </summary>
    /// <param name="damage">Raw damage to deal.</param>
    private bool TryPlayerAttackMonster(double damage)
    {
        if (_monsterService is null || damage <= 0)
            return false;

        var digState = _sessionController.CurrentDigState;
        if (digState?.DungeonLayout is null) return false;

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = (float)(seg.SegX * segSize + _world.Player.X);
        var playerAbsY = (float)(seg.SegY * segSize + _world.Player.Y);
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
        var depthLevel = digState.DungeonLayout.ResolveLevelIndex(playerAbsZ);
        if (depthLevel < 0) return false;

        var hit = _monsterService.TryAttackNearest(playerAbsX, playerAbsY, depthLevel, damage);
        if (hit is null) return false;

        var (monster, dealt) = hit.Value;

        // Block attacks through closed doors (spec 7.1)
        if (digState.Doors is not null &&
            MonsterAI.IsLosBlocked(playerAbsX, playerAbsY, monster.X, monster.Y,
                digState.Geometry, playerAbsZ, doors: digState.Doors))
            return false;

        // Sound: weapon impact + monster pain
        _soundService?.PlayAt(GameSoundId.WeaponHit, monster.X, monster.Y);
        _soundService?.PlayAt(GameSoundId.MonsterDamage, monster.X, monster.Y);

        // Set the monster's attack swing so the hit is visually obvious
        monster.AttackCooldownRemaining = MathF.Max(monster.AttackCooldownRemaining, 0.15f);

        // Knockback: push the hit monster away from the player
        var kbDx = monster.X - playerAbsX;
        var kbDy = monster.Y - playerAbsY;
        var kbDist = MathF.Sqrt(kbDx * kbDx + kbDy * kbDy);
        if (kbDist > 0.01f)
        {
            monster.X += kbDx / kbDist * MonsterAI.KnockbackDistance;
            monster.Y += kbDy / kbDist * MonsterAI.KnockbackDistance;
        }

        // Blood splatter at the monster's position
        _monsterService.AddBloodSplatter(monster.X, monster.Y, depthLevel);

        // Convert monster absolute position to screen position for floating text
        var localX = monster.X - seg.SegX * segSize;
        var localY = monster.Y - seg.SegY * segSize;
        var screenX = localX * _tileSize - _cameraPx.X;
        var screenY = localY * _tileSize - _cameraPx.Y - _tileSize * 0.5f;

        _floatingTexts.Add(new FloatingText
        {
            Text = $"Hit! -{dealt:F0}",
            Position = new Vector2((float)screenX, (float)screenY),
            Lifetime = 1.2f,
            DriftLeft = _floatingTextLeft
        });
        _floatingTextLeft = !_floatingTextLeft;

        return true;
    }

    /// <summary>
    /// Attempts to hit the nearest active corpse within melee range of the player.
    /// Applies damage and spawns floating hit text. Returns true if a corpse was hit.
    /// </summary>
    private bool TryPlayerAttackCorpse(double damage)
    {
        if (_monsterService is null || damage <= 0)
            return false;

        var digState = _sessionController.CurrentDigState;
        if (digState?.DungeonLayout is null) return false;

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = (float)(seg.SegX * segSize + _world.Player.X);
        var playerAbsY = (float)(seg.SegY * segSize + _world.Player.Y);
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);
        var depthLevel = digState.DungeonLayout.ResolveLevelIndex(playerAbsZ);
        if (depthLevel < 0) return false;

        var hit = _monsterService.TryAttackNearestCorpse(playerAbsX, playerAbsY, depthLevel, damage);
        if (hit is null) return false;

        var (corpse, dealt) = hit.Value;

        // Blood splatter at the corpse's position
        _monsterService.AddBloodSplatter(corpse.X, corpse.Y, depthLevel);

        // Convert corpse absolute position to screen position for floating text
        var localX = corpse.X - seg.SegX * segSize;
        var localY = corpse.Y - seg.SegY * segSize;
        var screenX = localX * _tileSize - _cameraPx.X;
        var screenY = localY * _tileSize - _cameraPx.Y - _tileSize * 0.5f;

        var text = corpse.IsActive ? $"Hit corpse! -{dealt:F0}" : "Corpse destroyed!";
        _floatingTexts.Add(new FloatingText
        {
            Text = text,
            Position = new Vector2((float)screenX, (float)screenY),
            Lifetime = 1.2f,
            DriftLeft = _floatingTextLeft
        });
        _floatingTextLeft = !_floatingTextLeft;
        return true;
    }
}

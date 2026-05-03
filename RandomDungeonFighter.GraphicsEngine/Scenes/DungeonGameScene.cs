using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.CoreGameEngine.Animation;
using Nez;
using Nez.Sprites;
using Nez.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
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
using RandomDungeonFighter.CoreGameEngine.Items.Processing;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Commands;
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
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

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
/// A part that has broken off a weapon and landed on the dungeon floor.
/// Rendered at its world tile position; right-click to pick up.
/// </summary>
internal sealed class DroppedPart
{
    public ItemPartComponent Part;
    public float WorldX;
    public float WorldY;
    public Texture2D? Texture;
    public int DepthLevel;
    public int DungeonIndex;
    public bool IsActive = true;
}

/// <summary>
/// A severed body part that has landed on the dungeon floor after flying off a monster.
/// Rendered at its world tile position; right-click to pick up.
/// </summary>
public sealed class DroppedLimb
{
    public BodyPartType PartType;
    public double Mass;
    public float WorldX;
    public float WorldY;
    public int DepthLevel;
    public int DungeonIndex;
    public Texture2D? Texture;
    /// <summary>Draw size in pixels (based on body part mass via log scale).</summary>
    public float DrawSize;
}

public sealed partial class DungeonGameScene : BaseScene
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
    private readonly MiningDamageService? _combatDamage;
    private readonly IMiningSwingOrchestrator? _combatOrchestrator;
    private readonly NezInputActionSource _input = new(new DungeonKeyMap());

    // ?? Sound system ??
    private SoundService? _soundService;
    private readonly GameSettings? _audioSettings;

    // ?? Monster system ??
    private MonsterService? _monsterService;
    private MonsterRenderer? _monsterRenderer;
    private bool _monstersSpawnedForLevel;
    private int _lastSpawnedDepthLevel = -1;
    private int _lastSpawnedDungeonIndex = -1;
    private readonly BleedService _playerBleedService = new();
    private readonly GripAssessmentService _gripAssessmentService = new();

    // ?? Combat pipeline services ??
    private CombatService? _combatService;
    private CreatureMeleeCombatService? _creatureMeleeCombat;
    private ISpeciesDefinitionService? _speciesDefinitionService;
    private CompactCombatConditionSnapshotBuilder? _compactConditionSnapshotBuilder;
    private CombatHitOutcome? _lastPlayerCombatOutcome;
    private GameTimeService? _gameTimeService;
    private DeathTimerService? _deathTimerService;
    private CorpseDecayService? _corpseDec;
    private ScrapCleanupService? _scrapCleanupService;
    private long _lastScrapCleanupGameDay = -1;
    private InjuryEffectService? _injuryEffectService;
    private IInjuryEffectDefinitionService? _injuryDefService;

    /// <summary>
    /// Wound drip particles are drawn manually in the dungeon sprite batch (under the player), not by <see cref="ScreenSpaceRenderer"/>.
    /// </summary>
    private const int CreatureBleedFloorParticleRenderLayer = -100;

    /// <summary>Manages wound-based drip particle emitters for bleeding creatures.</summary>
    private readonly CreatureDripManager _creatureDripMgr = new() { RenderLayer = CreatureBleedFloorParticleRenderLayer };

    /// <summary>Camera used only for screen-pixel creature bleed particle rendering in the dungeon pass.</summary>
    private Camera? _creatureBleedScreenCamera;

    /// <summary>Player bleed snapshot built during <see cref="TickPlayerBleed"/>, consumed from <see cref="RenderDungeon"/> by <see cref="TickCreatureDrips"/>.</summary>
    private CreatureBleedSnapshot? _playerBleedSnapshot;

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
    private Rendering.CreatureLimbRenderer? _playerLimbRenderer;
    private Effect? _ellipseClipEffect;
    private Texture2D? _grassTex;
    private Texture2D? _snowTex;
    private Texture2D? _stairsTex;
    private Texture2D? _stairsEntranceTex;

    private Texture2D?[] _tileVariants = new Texture2D?[6];
    private bool _tileVariantsLoadAttempted;

    private ContourRenderer? _contour;

    // ?? Render toggles ??????????????????????????????????????????????????????
    private readonly ComponentRenderState _renderState = new();
    private DungeonTileTextureManager? _dungeonTextures;

    private float _tileSize = 72f;
    private const float MinTileSize = 1.2f;
    private const float MaxTileSize = 200f;
    private const float ZoomStep = 4f;
    private const float CameraSmoothing = 8f;
    /// <summary>Master visual scale for creature sprites (limbs, monsters); not used for collision.</summary>
    private float _creatureSpriteScale = 1f;

    /// <summary>Player collision radius in tile units, independent of <see cref="_creatureSpriteScale"/>.</summary>
    private const float PlayerCollisionRadiusTiles = 0.1f;

    private Vector2 _cameraPx;
    private bool _wasSurfaceOrSpace;

    // Debug inspection camera (Y/G = Z layer, U/J/N/K = free pan, R = reset)
    private int _debugZOffset;
    private Vector2 _debugCameraOffsetTiles;
    private DensityMap? _debugMap;
    private bool _debugMapDirty;
    private const float DebugCameraSpeed = 15f;

    private int _prevScrollValue;
    private MouseState _prevMouse;

    // ?? Debug overlay flags ?????????????????????????????????????????????????
    private bool _showDebugInfo;
    private bool _showDebugWarnings;
    private bool _showDebugErrors;
    private int _debugViewLayer = -1;
    private bool _showCellDebug;
    private bool _arenaParticleProbeEnabled;

    private const int HudRenderLayer = 999;
    private const int ParticleRenderLayer = 998;
    private Stage? _hudStage;
    private SpriteAtlas? _forgeAtlas;
    private LabelStyle _fontSmallStyle;
    private LabelStyle _fontMedStyle;

    private AtlasTextButton? _backButton;
    private Table? _bottomRightHud;
    private bool _arenaQuitFightButtonAdded;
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
    private Rendering.CompactCombatConditionPanel? _compactCombatConditionPanel;
    private Label? _debugLayerInfoLabel;
    private CheckBox? _debugInfoCheck;
    private CheckBox? _debugWarnCheck;
    private CheckBox? _debugErrorCheck;
    private CheckBox? _debugCellCheck;
    private readonly Label?[] _debugLogLabels = new Label?[50];
    private Rendering.LimbInspectorPanel? _limbInspectorPanel;
    private readonly Rendering.LimbInspectorRuntimeState _limbInspectorRuntime = new();

    private (int X, int Y)? _hoverTile;
    private bool _contentLoaded;

    private InventoryPopupPanel? _inventoryPopup;

    // ── Mining / swing handler ──
    private MiningSwingHandler? _miningHandler;
    private DoorInteractionHandler? _doorHandler;
    private ItemPickupHandler? _pickupHandler;
    private WorldDropService? _worldDropService;
    private readonly List<ResourceChunkEntity> _fallbackDroppedResourceChunks = new();
    private readonly List<PlacedObject> _fallbackPlacedObjects = new();
    private Rendering.DungeonTileRenderer? _tileRenderer;
    private readonly SwingAnimState _swingAnim = new();
    private AttackId _playerSelectedAttackId = AttackId.Forward;
    private readonly System.Random _monsterSwingRng = new();
    private AttackMotionRunner? _playerAttackRunner;
    private AttackMotionTickResult _playerMeleeMotionSample;
    /// <summary>Countdown after a free-roam melee click; must hit 0 before the next player melee (matches mining cadence intent).</summary>
    private float _playerMeleeRecoveryRemaining;
    /// <summary>Base seconds between free-roam melee attempts at injury attack speed 1.0; injury slows by lengthening recovery.</summary>
    private const float PlayerMeleeBaseRecoverySeconds = 0.35f;
    private readonly List<DroppedPart> _droppedParts = new();
    private readonly List<DroppedLimb> _droppedLimbs = new();

    // -- Grip change detection --
    private EntityId? _lastKnownWeaponId;

    // ?? Footstep tracking ??
    private float _playerFootstepAccum;
    private const float FootstepDistanceThreshold = 0.55f;
    private readonly FloatingTextManager _floatingTextMgr = new();
    private readonly SeveredLimbManager _severedLimbMgr = new();

    // ── Severed limb blood drain ─────────────────────────────────────────
    private readonly SeveredLimbBloodDrainService _limbDrainService = new();
    private readonly BloodPoolManager _bloodPoolMgr = new();
    private readonly Dictionary<Guid, (Nez.Particles.ParticleEmitter Emitter, Nez.Particles.ParticleEmitterConfig Config, double InitialBlood)> _bloodDripEmitters = new();
    private SpaceRenderer? _spaceRenderer;
    private DebugOverlayRenderer? _debugOverlay;
    private readonly Dictionary<EntityId, Texture2D?> _droppedWeaponTextures = new();
    private FancyLabel? _modeValue;
    private FancyLabel? _digCountValue;

    // ── Dungeon objective HUD (Phase 11) ──
    private Label? _dungeonNameLabel;
    private Label? _dungeonThemeLabel;
    private Label? _dungeonDifficultyLabel;
    private Label? _dungeonObjectiveLabel;
    private Label? _dungeonStatusLabel;
    private Table? _dungeonInfoPanel;
    private int _activeDungeonIndex = -1;
    /// <summary>Dungeon index shown in the info panel while on the surface. -1 = hidden.</summary>
    private int _surfaceInfoDungeonIndex = -1;
    /// <summary>Enter button on the dungeon info panel (surface mode only).</summary>
    private TextButton? _dungeonEnterButton;
    /// <summary>All dungeon indices the player has entered this session, in order of first entry.</summary>
    private readonly List<int> _enteredDungeonIndices = new();
    /// <summary>Objectives panel shown while underground (all entered dungeons).</summary>
    private Table? _objectivesPanel;
    /// <summary>Per-row label pairs (Name, StatusDetail) for each entered dungeon's objective.</summary>
    private readonly List<(Label Name, Label Detail)> _objectiveRows = new();

    // ── Leave Dungeon popup (underground entrance) ──
    /// <summary>Popup shown when standing on a dungeon entrance tile underground.</summary>
    private Table? _leaveDungeonPopup;

    // ── Dungeon browser panel (surface mode, left side) ──
    private Table? _dungeonBrowserContainer;
    private Table? _dungeonBrowserContent;
    private TextButtonStyle? _browserButtonStyle;
    private readonly List<(TextButton Button, int DungeonIndex)> _dungeonBrowserButtons = new();
    private int _lastBrowserDungeonCount = -1;

    // ── Completion overlay (Phase 12) ──
    private float _completionOverlayTimer = -1f;
    private const float CompletionOverlayDuration = 5f;
    private const float CompletionFadeStart = 2f;

    // Resource bars (top-right, always visible)
    private StatusBar? _staminaBar;
    private StatusBar? _bloodBar;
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
    private SamplerState TileSamplerState => _renderState.Environment == ComponentRenderMode.FullGraphics ? SamplerState.LinearClamp : SamplerState.PointClamp;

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
            ? new MiningDamageService(definitionStore, derivedStatsService)
            : null;
        _combatOrchestrator = definitionStore is not null && derivedStatsService is not null
            ? ItemSystemFacadeFactory.CreateMiningOrchestrator(definitionStore, derivedStatsService)
            : null;

        CombatOutcomeProcessor? combatOutcomeProcessor = null;

        // Monster system
        if (definitionStore is not null)
        {
            // Seed species definitions so monsters spawn with body parts,
            // combat profiles, and blood/wound systems active.
            var speciesStore = new SpeciesDefinitionStore();
            InitialSpeciesData.SeedAll(speciesStore);

            // Combat pipeline services (dependency order)
            var equipService = new EquipService();
            var speciesDataPath = Path.Combine(AppContext.BaseDirectory, "Data", "species");
            var speciesDefService = new SpeciesDefinitionService(speciesStore, speciesDataPath);
            _speciesDefinitionService = speciesDefService;
            _deathTimerService = new DeathTimerService();
            var deathTimerService = _deathTimerService;
            var hitLocationService = new HitLocationService();
            var woundService = new WoundService();
            var injuryEffectService = new InjuryEffectService();
            _injuryEffectService = injuryEffectService;
            var injuryEffectsPath = Path.Combine(AppContext.BaseDirectory, "Data", "InjuryEffects");
            IInjuryEffectDefinitionService injuryDefService = new InjuryEffectDefinitionService(injuryEffectsPath);
            _injuryDefService = injuryDefService;
            var criticalInjuryService = new CriticalInjuryService(deathTimerService);
            var damageReportPool = new DamageReportPool();
            var damagePipelineService = new DamagePipelineService(
                hitLocationService, woundService, injuryEffectService,
                injuryDefService, criticalInjuryService, speciesDefService, damageReportPool,
                _characterService.ItemStorage);
            var severanceService = new SeveranceService(equipService);
            combatOutcomeProcessor = new CombatOutcomeProcessor(
                severanceService, equipService, criticalInjuryService, _characterService.ItemStorage);
            var materialAggregation = new MaterialAggregationService();
            var durabilityService = new DurabilityService(materialAggregation);
            _combatService = new CombatService(
                damagePipelineService,
                combatOutcomeProcessor,
                durabilityService: durabilityService,
                defs: definitionStore,
                itemStorage: _characterService.ItemStorage);
            _combatService.CombatResolved += OnCombatResolved;

            // Wire the pipeline into all CreatureEntity instances
            CreatureEntity.SetPipelineService(damagePipelineService);

            // Game time service
            _gameTimeService = new GameTimeService(new GameTimeSettings());

            // Corpse decay service (advances decay stages on dead creatures)
            if (_audioSettings is not null)
                _corpseDec = new CorpseDecayService(_gameTimeService, _audioSettings);

            if (_audioSettings is not null)
                _scrapCleanupService = new ScrapCleanupService(_gameTimeService, _audioSettings);

            // Build an attack builder so monsters use their actual weapon type (not hardcoded Blunt).
            // Requires DerivedStatsService — gracefully degrades to null (Blunt fallback) if unavailable.
            var attackBuilder = _derivedStatsService is not null
                ? new CombatAttackBuilder(new CombatContactPartSelector(), _derivedStatsService)
                : null;

            _monsterService = new MonsterService(
                speciesStore, definitionStore, Environment.TickCount,
                _characterService.ItemStorage, equipService,
                maxMonstersPerRoom: GameSessionStore.Current?.Config.MaxMonstersPerRoom ?? 20,
                maxMonstersPerCorridor: GameSessionStore.Current?.Config.MaxMonstersPerCorridor ?? 5,
                baseBudget: GameSessionStore.Current?.Config.MonsterBaseBudget ?? MonsterBudget.BaseBudget,
                maxPerLevelOverride: GameSessionStore.Current?.Config.MonsterMaxPerLevel ?? 0,
                attackBuilder: attackBuilder,
                injuryEffectService: injuryEffectService,
                injuryDefService: injuryDefService);
            _creatureMeleeCombat = new CreatureMeleeCombatService(_combatService, _monsterService, speciesStore);
            _monsterRenderer = new MonsterRenderer();
            _monsterRenderer.OnMonsterAnimationEvent += HandleMonsterAnimationEvent;
        }

        var session = GameSessionStore.Current
                   ?? throw new InvalidOperationException("No active dungeon session. Please start from the lobby.");

        // Register dungeon scenarios with the monster service for boss death detection
        if (_monsterService is not null && session.DungeonScenarios.Count > 0)
        {
            _monsterService.RegisterScenarios(session.DungeonScenarios.Values);
            _monsterService.DungeonObjectiveCompleted += OnDungeonObjectiveCompleted;
        }

        _sessionController = new GameSessionController(session, _multiplayer, _characterService,
            _injuryEffectService, _injuryDefService);
        _compactConditionSnapshotBuilder = new CompactCombatConditionSnapshotBuilder(
            _characterService.ItemStorage,
            _injuryEffectService,
            _injuryDefService,
            _definitionStore);

        // Restore mode/position state from a previous scene transition (save, crafting, etc.)
        if (session.LastControllerSnapshot is { } snapshot)
        {
            _sessionController.RestoreSnapshot(snapshot);
            session.LastControllerSnapshot = null;
        }

        // Wire the drop service and combat outcome processor.
        // WorldDropService must always be wired so monsters can drop items on death,
        // even when CurrentDigState is not yet available (use fallback sinks in that case).
        if (_monsterService is not null && combatOutcomeProcessor is not null)
        {
            var resourceSink = _sessionController.CurrentDigState?.ResourceChunks ?? _fallbackDroppedResourceChunks;
            var placedSink = _sessionController.CurrentDigState?.PlacedObjects ?? _fallbackPlacedObjects;
            _worldDropService = new WorldDropService(
                _monsterService.DroppedItemSink,
                resourceSink,
                placedSink);
            _monsterService.WorldDropService = _worldDropService;
            combatOutcomeProcessor.WorldDropService = _worldDropService;
            combatOutcomeProcessor.ResolveDropContext = target =>
            {
                if (target is MonsterInstance monster)
                {
                    return new DropActorContext(
                        monster.X,
                        monster.Y,
                        monster.DepthLevel,
                        monster.DungeonIndex,
                        string.IsNullOrWhiteSpace(target.SpeciesId) ? "generic" : target.SpeciesId);
                }

                var segSize = _sessionController.Session.Config.SegmentSizeTiles;
                var playerSeg = _world.Player.Position.Segment;
                var absX = (float)(playerSeg.SegX * segSize + _world.Player.X);
                var absY = (float)(playerSeg.SegY * segSize + _world.Player.Y);
                var playerAbsZ = (long)Math.Round(_sessionController.ZSlice * segSize);
                var depth = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(playerAbsZ) ?? 0;
                return new DropActorContext(
                    absX,
                    absY,
                    depth,
                    0,
                    string.IsNullOrWhiteSpace(target.SpeciesId) ? "generic" : target.SpeciesId);
            };
        }

        // Wire severed-limb PlacedObject storage into the current celestial body state (requires dig state).
        if (_monsterService is not null && _sessionController.CurrentDigState is { } digState)
        {
            _monsterService.PlacedObjectSink = digState.PlacedObjects;
        }

        _world = _sessionController.World;

        SyncPlayerCollisionFromCharacter();

        SubscribeSpatialEvents();
    }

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

    public override void Update()
    {
        base.Update();

        // Arena fight-end check (before any game logic)
        if (IsArenaMode && _arenaOverlayVisible)
            return; // Freeze gameplay when overlay is shown

        ArenaCheckFightEnd();

        // Advance game clock before any game logic
        _gameTimeService?.Update(Time.DeltaTime);

        // Track the current world reference (may change after segment swap)
        _world = _sessionController.World;

        var mouse = Mouse.GetState();
        var keyboard = Keyboard.GetState();

        _input.Update();

        if (_input.WasPressed(InputAction.ToggleDebugPanel))
        {
            _renderState.ShowDebugPanel = !_renderState.ShowDebugPanel;
            if (!_renderState.ShowDebugPanel)
                _debugViewLayer = -1;
            _debugWindowRoot?.SetVisible(_renderState.ShowDebugPanel);
            if (_debugStatusPanel is not null)
            {
                _debugStatusPanel.SetVisible(_renderState.ShowDebugPanel);
                // Collapse layout space when hidden so the status panel background
                // doesn't extend over the invisible debug rows.
                if (_renderState.ShowDebugPanel)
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

        ProcessKeyboardToggles();
        ProcessInventoryAndMenuKeys();

        // Block all game interaction (scrolling, hover, movement, digging) while popup is open
        var popupOpen = _inventoryPopup?.IsVisible ?? false;

        ProcessLimbInspectorKeys(popupOpen);

        var scrollDelta = mouse.ScrollWheelValue - _prevScrollValue;
        ProcessCameraAndZoom(keyboard, mouse, scrollDelta, popupOpen, blockScrollZoomForGameView: _compactCombatConditionPanel?.IsMouseOverCombatPanel(new Vector2(mouse.X, mouse.Y)) ?? false);
        TryCyclePlayerSwingType(scrollDelta, popupOpen);

        if (!popupOpen)
            UpdateHoverTile(mouse);
        else
            _hoverTile = null;

        // Hold-to-dig in underground mode, hold-to-dig on surface, click-to-attack otherwise
        if (_miningHandler is not null) _miningHandler.NoWeaponMessageCooldown -= Time.DeltaTime;

        // Update weapon swing animation
        _swingAnim.Tick(Time.DeltaTime);
        if (_playerMeleeRecoveryRemaining > 0f)
        {
            _playerMeleeRecoveryRemaining -= Time.DeltaTime;
            if (_playerMeleeRecoveryRemaining < 0f)
                _playerMeleeRecoveryRemaining = 0f;
        }
        var doorClickedThisFrame = false;
        if (!popupOpen && _sessionController.IsUndergroundMode)
        {
            // Door click interaction: single right-click on a door panel opens/closes it.
            // Uses sub-tile mouse world position for precise panel hit-testing.
            if (mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released)
            {
                var clickedUiDoor = IsMouseOverHud();
                // Compute sub-tile world position from mouse screen position
                var doorWorldX = (mouse.X + _cameraPx.X) / _tileSize;
                var doorWorldY = (mouse.Y + _cameraPx.Y) / _tileSize;
                if (!clickedUiDoor && (_doorHandler?.TryClickDoor(doorWorldX, doorWorldY) ?? false))
                {
                    // Door was interacted with — skip dig/attack and pickup on this click
                    if (_miningHandler is not null) _miningHandler.DigCooldown = 0.25f;
                    doorClickedThisFrame = true;
                }
            }

            _miningHandler?.ProcessDigSwing(mouse, underground: true, _hoverTile);
        }
        else if (!popupOpen && _sessionController.IsSurfaceMode)
        {
            // Left-click on a surface dungeon entry tile shows the dungeon info panel
            if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released
                && !IsMouseOverHud() && _hoverTile is { } surfTile)
            {
                var entryOverlay = _sessionController.SurfaceEntryOverlay;
                if (entryOverlay is not null
                    && surfTile.Y >= 0 && surfTile.Y < entryOverlay.GetLength(0)
                    && surfTile.X >= 0 && surfTile.X < entryOverlay.GetLength(1)
                    && entryOverlay[surfTile.Y, surfTile.X])
                {
                    _surfaceInfoDungeonIndex = _sessionController.ResolveSurfaceEntryDungeonIndex(surfTile.X, surfTile.Y);
                }
                else
                {
                    _surfaceInfoDungeonIndex = -1;
                }
            }

            _miningHandler?.ProcessDigSwing(mouse, underground: false, _hoverTile);
        }
        else if (!popupOpen && mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
        {
            if (!IsMouseOverHud())
                ProcessFreeRoamPlayerMelee();
        }

        if (IsArenaMode
            && _arenaParticleProbeEnabled
            && !popupOpen
            && mouse.LeftButton == ButtonState.Pressed
            && _prevMouse.LeftButton == ButtonState.Released
            && !IsMouseOverHud())
        {
            SpawnArenaParticleProbe(mouse.X, mouse.Y);
        }

        // Right-click: pick up dropped parts, weapons, limbs, or loot keys from corpses
        // Skip if a door was already interacted with on this frame
        if (!popupOpen && !doorClickedThisFrame && mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released
            && (_droppedParts.Count > 0 || _droppedLimbs.Count > 0 || (_monsterService is not null
                && (_monsterService.DroppedItems.Count > 0 || _monsterService.DeadMonsters.Count > 0))
                || (_sessionController.CurrentDigState?.ResourceChunks.Count > 0)
                || (_sessionController.CurrentDigState?.PlacedObjects.Count > 0)))
        {
            if (!IsMouseOverHud())
            {
                // Convert screen mouse position to world tile coordinates
                var worldX = (mouse.X + _cameraPx.X) / _tileSize;
                var worldY = (mouse.Y + _cameraPx.Y) / _tileSize;
                var clickPos = new Vector2(worldX, worldY);
                if (!(_pickupHandler?.TryLootCorpse(clickPos) ?? false))
                    if (!(_pickupHandler?.TryPickupDroppedPart(clickPos) ?? false))
                        if (!(_pickupHandler?.TryPickupDroppedLimb(clickPos) ?? false))
                            if (!(_pickupHandler?.TryPickupDroppedWeapon(clickPos) ?? false))
                                if (!(_pickupHandler?.TryPickupFloorChunk(clickPos) ?? false))
                                    _pickupHandler?.TryPickupPlacedObject(clickPos);
            }
        }

        var blockMoveForAttackMotion = _playerAttackRunner is not null;
        var input = popupOpen || blockMoveForAttackMotion
            ? InputState.None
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

        _sessionController.StrideSpeedMultiplier =
            _playerLimbRenderer?.StrideSpeedMultiplier ?? 1f;
        _sessionController.Update(input, Time.DeltaTime);

        // Update character body walk animation
        var isMoving = input.Up || input.Down || input.StrafeLeft || input.StrafeRight;
        _bodyRenderer?.Update(Time.DeltaTime, isMoving);
        _playerLimbRenderer?.Update(Time.DeltaTime, isMoving, _sessionController.EffectiveSpeedTilesPerSecond);

        // Detect weapon changes (equip/unequip/pickup/break) and recalculate grip
        {
            var currentWeaponId = _characterService.GetCurrentCharacter()?.MainHandItemId;
            if (currentWeaponId != _lastKnownWeaponId)
            {
                _lastKnownWeaponId = currentWeaponId;
                RecalculatePlayerGrip();
            }
        }

        // Dismiss surface dungeon info panel when the player starts moving
        if (isMoving && _sessionController.IsSurfaceMode)
            _surfaceInfoDungeonIndex = -1;

        // ?? Sound system per-frame update ?????????????????????????????
        ProcessSoundUpdate(isMoving);

        // Re-sync world reference after potential segment swap
        _world = _sessionController.World;
        ProcessPlayerAttackMotion(Time.DeltaTime);
        _world.Player.Rotation = _sessionController.FacingAngle;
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
        if (!popupOpen && _input.WasPressed(InputAction.DungeonHeadNod))
            _playerLimbRenderer?.PlayDungeonHeadNod();
        if (!popupOpen && _input.WasPressed(InputAction.LegKickLeft))
            _playerLimbRenderer?.PlayLeftLegKick();
        if (!popupOpen && _input.WasPressed(InputAction.LegKickRight))
            _playerLimbRenderer?.PlayRightLegKick();
        if (_input.WasPressed(InputAction.ToggleContours)) _renderState.ShowContours = !_renderState.ShowContours;
        if (_input.WasPressed(InputAction.ToggleContourMask)) _renderState.ShowContourMask = !_renderState.ShowContourMask;
        if (_input.WasPressed(InputAction.ToggleDistanceField)) _renderState.ShowDistanceField = !_renderState.ShowDistanceField;
        if (_input.WasPressed(InputAction.ToggleFloor)) _renderState.ShowFloor = !_renderState.ShowFloor;
        if (_input.WasPressed(InputAction.ToggleInteriorWalls)) _renderState.ShowInteriorWalls = !_renderState.ShowInteriorWalls;
        if (_input.WasPressed(InputAction.ToggleExteriorWalls)) _renderState.ShowExteriorWalls = !_renderState.ShowExteriorWalls;

        ProcessMovementInput(keyboard);

        // Regenerate stamina between swings (paused during swing cooldown)
        ProcessStaminaRegen();

        // Update monster system (underground or arena)
        if ((_sessionController.IsUndergroundMode || IsArenaMode) && _monsterService is not null)
        {
            UpdateMonsters(Time.DeltaTime);
        }

        // Tick death timers on all living monsters (vital organ failure countdowns)
        if (_deathTimerService is not null && _monsterService is not null && _gameTimeService is not null)
        {
            var deltaGameSec = _gameTimeService.DeltaGameTime;
            var playerCharacter = _characterService.GetCurrentCharacter();
            if (playerCharacter is not null && playerCharacter.DeathState is not null && !playerCharacter.DeathState.IsDead)
                _deathTimerService.Tick(playerCharacter, deltaGameSec);

            foreach (var m in _monsterService.Monsters)
            {
                if (m.DeathState is not null && !m.DeathState.IsDead)
                    _deathTimerService.Tick(m, deltaGameSec);
            }
        }

        // Advance corpse decay stages on dead creatures
        _corpseDec?.Update(_monsterService?.DeadMonsters ?? (IEnumerable<CreatureEntity>)Array.Empty<CreatureEntity>());

        // Run scrap cleanup once per game-day
        if (_scrapCleanupService is not null && _gameTimeService is not null
            && _sessionController.CurrentDigState is { } scrapDigState)
        {
            var currentGameDay = (long)(_gameTimeService.TotalGameSeconds / 86400.0);
            if (currentGameDay > _lastScrapCleanupGameDay)
            {
                _lastScrapCleanupGameDay = currentGameDay;
                _scrapCleanupService.Cleanup(scrapDigState.PlacedObjects);
            }
        }

        UpdateHudLabels();
        UpdateFloatingTexts();
        var showLimbPanel = _renderState.ShowLimbInspectorPanel && _renderState.ShowLimbInspectorPanelUi;
        _limbInspectorPanel?.UpdateVisibility(showLimbPanel);
        _limbInspectorPanel?.RefreshPyrLabels(_limbInspectorRuntime);
        if (_tileRenderer is not null)
            _tileRenderer.HiddenPartTypes = _limbInspectorPanel?.HiddenTypes;
        if (_monsterRenderer is not null)
            _monsterRenderer.HiddenPartTypes = _limbInspectorPanel?.HiddenTypes;
        _severedLimbMgr.Update(Time.DeltaTime);
        TickLimbBloodDrain(Time.DeltaTime);

        if (_completionOverlayTimer > 0f)
            _completionOverlayTimer -= Time.DeltaTime;

        UpdateMeleeHitboxDebugOverlayForFrame();

        _prevScrollValue = mouse.ScrollWheelValue;
        _prevMouse = mouse;
    }

    /// <summary>
    /// Keeps melee weapon hitbox debug geometry aligned with the player during the swing animation;
    /// clears it when collision debug is off or the swing has finished (avoids stale world-space boxes).
    /// </summary>
    private void UpdateMeleeHitboxDebugOverlayForFrame()
    {
        if (_creatureMeleeCombat is null)
            return;

        var collisionDbg = _renderState.Collision != ComponentRenderMode.Invisible;
        if (!collisionDbg)
        {
            _creatureMeleeCombat.ClearMeleeHitboxDebugSnapshot();
            return;
        }

        if (!_swingAnim.IsActive)
        {
            _creatureMeleeCombat.ClearMeleeHitboxDebugSnapshot();
            return;
        }

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive)
            return;

        if (IsArenaMode)
            _creatureMeleeCombat.RefreshPlayerMeleeHitboxDebugPreview(BuildPlayerMeleeDebugRequest(character, GetArenaContext()));
        else if (TryGetDungeonContext(out var dungeonCtx))
            _creatureMeleeCombat.RefreshPlayerMeleeHitboxDebugPreview(BuildPlayerMeleeDebugRequest(character, dungeonCtx));
    }

    private PlayerMeleeAttackRequest BuildPlayerMeleeCombatRequest(Character character, in PlayerContext ctx)
    {
        float? weaponOx = null;
        float? weaponOy = null;
        if (_tileRenderer is not null &&
            _tileRenderer.TryGetPlayerWeaponGripWorldTiles(
                character,
                ctx.PlayerAbsX,
                ctx.PlayerAbsY,
                ctx.SegOffsetX,
                ctx.SegOffsetY,
                _sessionController.FacingAngle,
                _tileSize,
                _cameraPx,
                out var gx,
                out var gy))
        {
            weaponOx = gx;
            weaponOy = gy;
        }

        var script = AttackMotionScripts.Get(_playerSelectedAttackId);
        AttackMotionPhase phase;
        float facing;
        float originAbsX;
        float originAbsY;
        IReadOnlyCollection<EntityId>? excluded = null;

        if (_playerAttackRunner is not null)
        {
            phase = _playerMeleeMotionSample.Phase;
            facing = _playerMeleeMotionSample.FacingRadians;
            originAbsX = _playerMeleeMotionSample.WorldXTiles;
            originAbsY = _playerMeleeMotionSample.WorldYTiles;
            excluded = _playerAttackRunner.AlreadyHitDefenderIds;
        }
        else
        {
            phase = script.Phases[0];
            facing = _sessionController.FacingAngle;
            originAbsX = ctx.PlayerAbsX;
            originAbsY = ctx.PlayerAbsY;
        }

        var posture = LerpPosture(phase.PostureStart, phase.PostureEnd, 0.5f);

        return new PlayerMeleeAttackRequest
        {
            Attacker = character,
            AttackerFacingRadians = facing,
            PlayerAbsX = originAbsX,
            PlayerAbsY = originAbsY,
            PlayerAbsZ = ctx.PlayerAbsZ,
            DepthLevel = ctx.DepthLevel,
            PlayerDungeonIndex = ctx.DungeonIndex,
            Geometry = ctx.Geometry,
            Doors = ctx.Doors,
            WeaponOriginWorldX = weaponOx,
            WeaponOriginWorldY = weaponOy,
            WeaponReachTiles = 0f,
            SwingShape = phase.Shape,
            ShapeGeometry = phase.Geometry,
            HeightAim = phase.HeightAim,
            Posture = posture,
            ExcludedDefenderIds = excluded
        };
    }

    private static PostureModifier LerpPosture(PostureModifier a, PostureModifier b, float u) =>
        new(
            a.HeightLiftMetres + (b.HeightLiftMetres - a.HeightLiftMetres) * u,
            a.HeightScale + (b.HeightScale - a.HeightScale) * u);

    private PlayerMeleeAttackRequest BuildPlayerMeleeDebugRequest(Character character, in PlayerContext ctx) =>
        BuildPlayerMeleeCombatRequest(character, ctx);

    private void ApplyPlayerWorldPositionFromAbsolute(float absX, float absY)
    {
        if (IsArenaMode || _sessionController.CurrentDigState?.DungeonLayout is null)
        {
            _world.Player.X = absX;
            _world.Player.Y = absY;
            return;
        }

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        _world.Player.X = absX - seg.SegX * segSize;
        _world.Player.Y = absY - seg.SegY * segSize;
    }

    private PlayerContext GetPlayerCombatContextResolved()
    {
        if (IsArenaMode)
            return GetArenaContext();
        if (TryGetDungeonContext(out var ctx))
            return ctx;
        return GetArenaContext();
    }

    private void ProcessPlayerAttackMotion(float dt)
    {
        if (_playerAttackRunner is null || _creatureMeleeCombat is null)
            return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive)
        {
            _playerAttackRunner = null;
            return;
        }

        var tick = _playerAttackRunner.Tick(dt);
        _playerMeleeMotionSample = tick;

        _sessionController.FacingAngle = tick.FacingRadians;
        ApplyPlayerWorldPositionFromAbsolute(tick.WorldXTiles, tick.WorldYTiles);

        var ctx = GetPlayerCombatContextResolved();

        if (tick.ShouldResolveHits)
        {
            var melee = _creatureMeleeCombat.ResolvePlayerVsNearestMonster(
                BuildPlayerMeleeCombatRequest(character, ctx));
            foreach (var id in melee.NewlyHitDefenderIds)
                _playerAttackRunner.AlreadyHitDefenderIds.Add(id);
            ApplyPlayerMeleeResolveFeedback(melee, ctx);
        }

        if (tick.Completed)
        {
            _playerAttackRunner.GetCompletionFacingPosition(out var face, out var wx, out var wy);
            _sessionController.FacingAngle = face;
            ApplyPlayerWorldPositionFromAbsolute(wx, wy);
            _playerAttackRunner = null;
        }
    }

    /// <summary>Audio/VFX for player vs monsters resolve (also used by mining attacks).</summary>
    private bool ApplyPlayerMeleeResolveFeedback(PlayerMeleeAttackResult melee, in PlayerContext ctx)
    {
        if (!melee.ConsumedSwingAtTarget &&
            melee.Kind is MeleeStrikeOutcomeKind.NoTargetInRange or MeleeStrikeOutcomeKind.LineOfSightBlocked)
            return false;

        var outcomes = melee.TargetOutcomes;
        if (outcomes.Count == 0 && melee.Monster is not null)
        {
            outcomes = new List<PlayerMeleeTargetOutcome>
            {
                new PlayerMeleeTargetOutcome
                {
                    Monster = melee.Monster,
                    Kind = melee.Kind,
                    ContactedWeaponPartId = melee.ContactedWeaponPartId,
                    FeedbackDamage = melee.FeedbackDamage,
                    FeedbackWorldX = melee.FeedbackWorldX,
                    FeedbackWorldY = melee.FeedbackWorldY,
                    HitOutcome = melee.HitOutcome,
                    SeveredParts = melee.SeveredParts
                }
            };
        }

        for (var i = 0; i < outcomes.Count; i++)
        {
            var outcome = outcomes[i];
            var (screenX, screenY) = ctx.WorldToScreen(outcome.FeedbackWorldX, outcome.FeedbackWorldY, _tileSize, _cameraPx);

            switch (outcome.Kind)
            {
                case MeleeStrikeOutcomeKind.PreRollMiss:
                case MeleeStrikeOutcomeKind.StrikeResolvedNoContact:
                    _soundService?.PlayAt(GameSoundId.WeaponMiss, outcome.FeedbackWorldX, outcome.FeedbackWorldY);
                    _floatingTextMgr.Spawn("Miss!", new Vector2(screenX, screenY), lifetime: 1.0f);
                    break;
                case MeleeStrikeOutcomeKind.LandedNoDamage:
                    _soundService?.PlayAt(GameSoundId.WeaponHit, outcome.FeedbackWorldX, outcome.FeedbackWorldY);
                    _floatingTextMgr.Spawn("Blocked!", new Vector2(screenX, screenY), lifetime: 1.0f);
                    break;
                case MeleeStrikeOutcomeKind.Damaged:
                case MeleeStrikeOutcomeKind.Severed:
                case MeleeStrikeOutcomeKind.Killed:
                    _soundService?.PlayAt(GameSoundId.WeaponHit, outcome.FeedbackWorldX, outcome.FeedbackWorldY);
                    _soundService?.PlayAt(GameSoundId.MonsterDamage, outcome.FeedbackWorldX, outcome.FeedbackWorldY);
                    if (outcome.FeedbackDamage > 0)
                        _floatingTextMgr.Spawn($"Hit! -{outcome.FeedbackDamage:F0}", new Vector2(screenX, screenY), lifetime: 1.2f);
                    else if (outcome.Kind == MeleeStrikeOutcomeKind.Severed)
                        _floatingTextMgr.Spawn("Severed!", new Vector2(screenX, screenY), lifetime: 1.3f);
                    else if (outcome.Kind == MeleeStrikeOutcomeKind.Killed)
                        _floatingTextMgr.Spawn("Killed!", new Vector2(screenX, screenY), lifetime: 1.3f);
                    break;
                default:
                    continue;
            }

            if (outcome.SeveredParts is not { Count: > 0 } severed)
                continue;

            var dirX = outcome.FeedbackWorldX - ctx.PlayerAbsX;
            var dirY = outcome.FeedbackWorldY - ctx.PlayerAbsY;
            var dirLen = MathF.Sqrt(dirX * dirX + dirY * dirY);
            if (dirLen > 0.01f) { dirX /= dirLen; dirY /= dirLen; }
            else { dirX = 1f; dirY = 0f; }

            foreach (var limb in severed)
            {
                _severedLimbMgr.Spawn(
                    screenX, screenY,
                    limb.PartType, limb.Mass, limb.DamageDealt,
                    dirX, dirY,
                    outcome.FeedbackWorldX, outcome.FeedbackWorldY,
                    ctx.DepthLevel, outcome.Monster.DungeonIndex,
                    _tileSize,
                    limb.SpeciesId,
                    limb.BloodVolumeLitres,
                    limb.BloodColorPacked);

                _floatingTextMgr.Spawn($"{limb.PartType} severed!",
                    new Vector2(screenX, screenY - 20f), lifetime: 1.5f);
            }
        }

        return true;
    }

    private void ProcessKeyboardToggles()
    {
        if (_input.WasPressed(InputAction.MasterDebugToggle))
            _renderState.ApplyMasterToggle();
        if (_input.WasPressed(InputAction.CycleEnvironment))
            _renderState.Environment = ComponentRenderState.Cycle(_renderState.Environment);
        if (_input.WasPressed(InputAction.CycleCreatures))
            _renderState.Creatures = ComponentRenderState.Cycle(_renderState.Creatures);
        if (_input.WasPressed(InputAction.CycleBlood))
            _renderState.Blood = ComponentRenderState.Cycle(_renderState.Blood);
        if (_input.WasPressed(InputAction.CycleCorpses))
            _renderState.Corpses = ComponentRenderState.Cycle(_renderState.Corpses);
        if (_input.WasPressed(InputAction.CycleCollision))
            _renderState.Collision = ComponentRenderState.Cycle(_renderState.Collision);
        if (_input.WasPressed(InputAction.CycleLos))
            _renderState.Los = ComponentRenderState.Cycle(_renderState.Los);
        if (_input.WasPressed(InputAction.CycleCombatDebug))
            _renderState.CombatDebug = ComponentRenderState.Cycle(_renderState.CombatDebug);
        if (_input.WasPressed(InputAction.ToggleTileCoords))
            _renderState.ShowTileCoords = !_renderState.ShowTileCoords;
        if (_input.WasPressed(InputAction.ToggleCollisionDiagnostics))
            _renderState.ShowCollisionDiagnostics = !_renderState.ShowCollisionDiagnostics;
        if (IsArenaMode && _input.WasPressed(InputAction.ToggleArenaParticleProbe))
            _arenaParticleProbeEnabled = !_arenaParticleProbeEnabled;
        if (_input.WasPressed(InputAction.ToggleLimbInspectorPanel))
            _renderState.ShowLimbInspectorPanelUi = !_renderState.ShowLimbInspectorPanelUi;

        // Debug limb inspection: toggle head + torso visibility (same hidden set as limb inspector panel)
        if (_input.WasPressed(InputAction.ToggleHeadTorsoVisibility) && _limbInspectorPanel is not null)
        {
            var hidden = _limbInspectorPanel.HiddenTypes;
            if (hidden.Contains(BodyPartType.Head))
            {
                hidden.Remove(BodyPartType.Head);
                hidden.Remove(BodyPartType.Torso);
            }
            else
            {
                hidden.Add(BodyPartType.Head);
                hidden.Add(BodyPartType.Torso);
            }
        }
    }

    /// <summary>
    /// Player limb inspector: arrows adjust pitch/rotation for the selected type; PageDown/RShift adjust roll;
    /// PageUp toggles visibility; Insert resets offsets for the selection; Backspace clears all offsets.
    /// Gated when inventory is open or when creatures are not drawn (invisible layer).
    /// </summary>
    private void ProcessLimbInspectorKeys(bool popupOpen)
    {
        if (popupOpen || !_renderState.ShowLimbInspectorPanel)
            return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || character.BodyParts.Count == 0)
            return;

        var parts = character.BodyParts;
        var panel = _limbInspectorPanel;
        var sel = panel?.SelectedPartType;

        if (_input.WasPressed(InputAction.LimbInspectorPitchUp))
            _limbInspectorRuntime.StepPitch(sel, parts, 1);
        if (_input.WasPressed(InputAction.LimbInspectorPitchDown))
            _limbInspectorRuntime.StepPitch(sel, parts, -1);
        if (_input.WasPressed(InputAction.LimbInspectorRotateRight))
            _limbInspectorRuntime.StepRotation(sel, parts, 1);
        if (_input.WasPressed(InputAction.LimbInspectorRotateLeft))
            _limbInspectorRuntime.StepRotation(sel, parts, -1);
        if (_input.WasPressed(InputAction.LimbInspectorRollRight))
            _limbInspectorRuntime.StepRoll(sel, parts, 1);
        if (_input.WasPressed(InputAction.LimbInspectorRollLeft))
            _limbInspectorRuntime.StepRoll(sel, parts, -1);

        if (_input.WasPressed(InputAction.LimbInspectorResetSelected))
            _limbInspectorRuntime.ResetSelected(sel);

        if (_input.WasPressed(InputAction.LimbInspectorResetAll))
            _limbInspectorRuntime.ResetAll();
    }

    private void ProcessInventoryAndMenuKeys()
    {
        if (_input.WasPressed(InputAction.ToggleInventory))
            _inventoryPopup?.Toggle();

        var combatPanelBlocked = _inventoryPopup?.IsVisible ?? false;
        if (!combatPanelBlocked && _input.WasPressed(InputAction.ToggleCombatConditionPanel))
        {
            var next = !(_compactCombatConditionPanel?.IsHudVisible ?? false);
            _compactCombatConditionPanel?.SetHudVisible(next);
        }

        if (_input.WasPressed(InputAction.OpenCrafting))
        {
            var digState = _sessionController.CurrentDigState;
            if (_monsterService is not null && digState is not null)
                _monsterService.PersistToDigState(digState);
            _sessionController.SaveSnapshot();
            _onOpenCrafting?.Invoke();
        }

        if (_input.WasPressed(InputAction.OpenMenu))
        {
            var digState = _sessionController.CurrentDigState;
            if (_monsterService is not null && digState is not null)
                _monsterService.PersistToDigState(digState);
            _sessionController.SaveSnapshot();
            _onOpenSaveGame?.Invoke();
        }
    }

    private void ProcessCameraAndZoom(KeyboardState keyboard, MouseState mouse, int scrollDelta, bool popupOpen, bool blockScrollZoomForGameView)
    {
        if (!popupOpen && scrollDelta != 0 && !blockScrollZoomForGameView)
            _tileSize = Math.Clamp(_tileSize + (MathF.Sign(scrollDelta) * ZoomStep), MinTileSize, MaxTileSize);
    }

    private void ProcessSoundUpdate(bool isMoving)
    {
        if (_soundService is null) return;

        _soundService.Update(Time.DeltaTime);

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var listenX = (float)(seg.SegX * segSize + _world.Player.X);
        var listenY = (float)(seg.SegY * segSize + _world.Player.Y);
        _soundService.SetListenerPosition(listenX, listenY);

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

    private void ProcessMovementInput(KeyboardState keyboard)
    {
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
            {
                _sessionController.EnterUnderground();
                _surfaceInfoDungeonIndex = -1;
            }
            if (_input.WasPressed(InputAction.CycleEntryNext))
            {
                _sessionController.CycleSurfaceEntry(1);
                _world = _sessionController.World;
                _surfaceInfoDungeonIndex = -1;
            }
            if (_input.WasPressed(InputAction.CycleEntryPrev))
            {
                _sessionController.CycleSurfaceEntry(-1);
                _world = _sessionController.World;
                _surfaceInfoDungeonIndex = -1;
            }
        }
        else if (_sessionController.IsUndergroundMode)
        {
            var yPressed = _input.WasPressed(InputAction.DebugZUp);
            var gPressed = _input.WasPressed(InputAction.DebugZDown);
            var rPressed = _input.WasPressed(InputAction.DebugCamReset);
            if (yPressed) { _debugZOffset++; _debugMapDirty = true; }
            if (gPressed) { _debugZOffset--; _debugMapDirty = true; }
            if (_input.IsPressed(InputAction.DebugCamUp)) _debugCameraOffsetTiles.Y -= DebugCameraSpeed * Time.DeltaTime;
            if (_input.IsPressed(InputAction.DebugCamDown)) _debugCameraOffsetTiles.Y += DebugCameraSpeed * Time.DeltaTime;
            if (_input.IsPressed(InputAction.DebugCamLeft)) _debugCameraOffsetTiles.X -= DebugCameraSpeed * Time.DeltaTime;
            if (_input.IsPressed(InputAction.DebugCamRight)) _debugCameraOffsetTiles.X += DebugCameraSpeed * Time.DeltaTime;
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
                if (_sessionController.TryStairsZLevel(-1))
                    _world = _sessionController.World;
                else if (_sessionController.TrySurfaceExit())
                    _world = _sessionController.World;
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
    }

    private void ProcessStaminaRegen()
    {
        var regenCharacter = _characterService.GetCurrentCharacter();
        if (regenCharacter is null || (_miningHandler?.DigCooldown ?? 0f) > 0f) return;

        var regen = Math.Max(0.0, regenCharacter.StaminaRegenPerSecond) * Time.DeltaTime;
        regenCharacter.StaminaCurrent = Math.Min(regenCharacter.StaminaMax, regenCharacter.StaminaCurrent + regen);
        regenCharacter.RegenerateLifeforceFromEssence(Time.DeltaTime);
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

        // Only clamp camera in legacy (non-spatial) mode; spatial mode uses continuous camera.
        // Arena mode skips clamping so the room stays centred even when smaller than the viewport.
        if (_sessionController.Spatial is null && !IsArenaMode)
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

        // Snap camera to whole-pixel coordinates so that (int)(origin + worldCoord * tileSize)
        // truncates consistently for ALL items regardless of fractional world positions.
        // Without this, sub-pixel camera drift from Lerp smoothing causes floor items with
        // fractional tile coords (blood, limbs, parts) to jitter ±1px independently each frame.
        _cameraPx = new Vector2(MathF.Round(_cameraPx.X), MathF.Round(_cameraPx.Y));

        var origin = -_cameraPx - _debugCameraOffsetTiles * _tileSize;

        TickCreatureDrips(Time.DeltaTime, origin);
        ConsumeHitBursts(origin);

        if (_sessionController.IsSpaceMode)
        {
            _spaceRenderer?.DrawSpaceView(sb, origin, _renderState.ShowPlayer && _tileRenderer is not null
                ? (Action<SpriteBatch, Vector2>)_tileRenderer.DrawPlayerSprite
                : null);
            return;
        }

        if (_debugViewLayer >= 0)
        {
            DrawLayerDebugView(sb, origin, _debugViewLayer);
            _debugOverlay?.DrawTileDurability(sb, origin, _showCellDebug, _debugViewLayer);
            DrawSeveredLimbs(sb);
            DrawFloatingTexts(sb);
            DrawCompletionOverlay(sb);
            return;
        }

        var playerLayer = GetPlayerLayer();
        if (playerLayer > 0 && !(_renderState.ShowContourMask && _contour is not null))
        {
            DrawLayerDebugView(sb, origin, playerLayer);

            if (_renderState.ShowContours && _contour is not null)
            {
                sb.Begin(samplerState: SamplerState.PointClamp);
                _contour.Draw(sb, _world, origin, _tileSize);
                sb.End();
            }

            if (_renderState.ShowPlayer)
            {
                var seg2 = _world.Player.Position.Segment;
                var segSize2 = _sessionController.Session.Config.SegmentSizeTiles;
                var dl2 = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(
                    (long)System.Math.Round(_sessionController.ZSlice * segSize2)) ?? 0;
                sb.Begin(samplerState: SamplerState.PointClamp);
                _tileRenderer?.DrawMonsters(sb, origin, SamplerState.PointClamp);
                _tileRenderer?.DrawPlayerSprite(sb, origin);
                _pickupHandler?.DrawDroppedLimbs(sb, origin, seg2.SegX, seg2.SegY, segSize2, dl2);
                sb.End();
            }

            _debugOverlay?.DrawTileDurability(sb, origin, _showCellDebug, _debugViewLayer);
            DrawSeveredLimbs(sb);
            DrawFloatingTexts(sb);
            DrawCompletionOverlay(sb);
            return;
        }

        if (_renderState.ShowContourMask && _contour is not null)
        {
            DrawContourMaskPath(sb, origin, map);
            DrawCompletionOverlay(sb);
            return;
        }

        DrawBasicTilePath(sb, origin, map);
        DrawCompletionOverlay(sb);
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

        if (_renderState.ShowFloor)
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

        if (_renderState.ShowInteriorWalls)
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

        if (_renderState.ShowExteriorWalls)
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

        if (_renderState.ShowDistanceField && _px is not null)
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

        _tileRenderer?.DrawFloorHoles(sb, origin, GetPlayerLayer(), stencilInside);

        if (_sessionController.IsUndergroundMode)
            _doorHandler?.DrawDoorInstances(sb, origin);

        if (_renderState.ShowPlayer)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            _tileRenderer?.DrawMonsters(sb, origin, SamplerState.PointClamp);
            _tileRenderer?.DrawPlayerSprite(sb, origin);
            _tileRenderer?.DrawRemotePlayers(sb, origin);
            sb.End();
            if (_pickupHandler is not null)
            {
                var dlSeg = _world.Player.Position.Segment;
                var dlSegSize = _sessionController.Session.Config.SegmentSizeTiles;
                var dlDepth = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(
                    (long)System.Math.Round(_sessionController.ZSlice * dlSegSize)) ?? 0;
                sb.Begin(samplerState: SamplerState.PointClamp);
                _pickupHandler.DrawDroppedLimbs(sb, origin, dlSeg.SegX, dlSeg.SegY, dlSegSize, dlDepth);
                _pickupHandler.DrawFloorChunks(sb, origin);
                sb.End();
            }
        }

        device.DepthStencilState = DepthStencilState.None;

        if (_renderState.ShowContours)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            _contour.Draw(sb, _world, origin, _tileSize);
            sb.End();
        }

        _debugOverlay?.DrawCollisionDebug(sb, origin, _renderState.Collision != ComponentRenderMode.Invisible,
            _renderState.Collision != ComponentRenderMode.Invisible && _renderState.ShowCollisionDiagnostics);
        _debugOverlay?.DrawLosDebug(sb, origin, _renderState.Los != ComponentRenderMode.Invisible);
        _debugOverlay?.DrawTileDurability(sb, origin, _showCellDebug, _debugViewLayer);
    }

    private void DrawBasicTilePath(SpriteBatch sb, Vector2 origin, DensityMap map)
    {
        // Skip neighbor rendering in surface mode — neighbors have non-projected density maps
        if (!_sessionController.IsSurfaceMode)
            _tileRenderer?.DrawNeighborSegments(sb, origin);

        // In celestial body mode (no dungeon layout), use rock texture for all tiles
        var rockMode = _sessionController.Session.Layout is null && _sessionController.Spatial is not null;
        var surfaceTiles = _sessionController.SurfaceTileTypes;
        var underground = _sessionController.IsUndergroundMode;

        // Render transparent depth layers showing the sphere curving away
        // (only in cross-section mode, not surface or underground mode)
        if (rockMode && !_sessionController.IsSurfaceMode && !underground)
            _tileRenderer?.DrawSphereDepthLayers(sb, origin);

        // Draw departure transition layers (stars + planet disc) behind the fading surface tiles
        if (_sessionController.IsSurfaceMode && _sessionController.SurfaceAltitude > 0)
            _spaceRenderer?.DrawDepartureTransition(sb);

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
                    if (_renderState.Environment == ComponentRenderMode.FullGraphics && _dungeonTextures is not null && _dungeonTextures.IsLoaded)
                    {
                        _tileRenderer?.DrawUndergroundGameTile(sb, map, x, y, r, tileType, _world.Player.Position.Segment, _tileSize);
                        continue;
                    }

                    // Stairs get a dedicated texture with rotation and subtype tint
                    if (tileType == VoxelTileType.Stairs)
                    {
                        _tileRenderer?.DrawStairTile(sb, r, map.SampleDirection(x, y), map.SampleMarker(x, y));
                        continue;
                    }

                    // Stair-related junctions: use the stair texture with the
                    // appropriate subtype tint instead of a flat colour block.
                    if (tileType == VoxelTileType.JunctionEntrance)
                    {
                        _tileRenderer?.DrawStairTile(sb, r, map.SampleDirection(x, y), (byte)6);
                        continue;
                    }
                    if (tileType == VoxelTileType.JunctionStairs)
                    {
                        // Could be CorridorToStairsTop (4) or CorridorToStairsBottom (8);
                        // use the marker stored on the tile for the correct tint.
                        _tileRenderer?.DrawStairTile(sb, r, map.SampleDirection(x, y), map.SampleMarker(x, y));
                        continue;
                    }
                    if (tileType == VoxelTileType.JunctionRoomStairs)
                    {
                        _tileRenderer?.DrawStairTile(sb, r, map.SampleDirection(x, y), (byte)7);
                        continue;
                    }

                    var tileColor = _tileRenderer is not null
                        ? _tileRenderer.GetVoxelTileDebugColor(tileType, map, x, y)
                        : new Color(50, 50, 50);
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
                        _tileRenderer?.DrawDirectionArrow(sb, r, map.SampleDirection(x, y));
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
                        var jEdgeSides = Rendering.DungeonTileRenderer.JunctionConnectedSides(tileType, map.SampleDirection(x, y));
                        if (jEdgeSides != 0) _tileRenderer?.DrawEdgeLines(sb, r, jEdgeSides);
                    }
                    continue;
                }

                // In rockMode, solid tiles are void (outside sphere) — don't render them
                if (rockMode && solid)
                    continue;

                if (solid && !_renderState.ShowExteriorWalls)
                    continue;
                if (!solid && !_renderState.ShowFloor)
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

                // Draw surface dungeon entries as stairs entrance graphic
                if (!solid
                    && _sessionController.SurfaceEntryOverlay is { } entryOverlay
                    && y < entryOverlay.GetLength(0) && x < entryOverlay.GetLength(1)
                    && entryOverlay[y, x])
                {
                    var entranceTex = _stairsEntranceTex ?? _px;
                    if (entranceTex is not null)
                        sb.Draw(entranceTex, rect, Color.White * altitudeOpacity);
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

            if (_renderState.ShowPlayer)
            {
                _tileRenderer?.DrawMonsters(sb, origin, TileSamplerState);
                _tileRenderer?.DrawPlayerSprite(sb, origin);
                _tileRenderer?.DrawRemotePlayers(sb, origin);
            }

            var limbSeg = _world.Player.Position.Segment;
            var limbSegSize = _sessionController.Session.Config.SegmentSizeTiles;
            var limbDepth = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(
                (long)System.Math.Round(_sessionController.ZSlice * limbSegSize)) ?? 0;
            _pickupHandler?.DrawDroppedLimbs(sb, origin, limbSeg.SegX, limbSeg.SegY, limbSegSize, limbDepth);
            _pickupHandler?.DrawFloorChunks(sb, origin);
        }

        sb.End();

        if (underground)
        {
            _tileRenderer?.DrawFloorHoles(sb, origin, GetPlayerLayer());
            _doorHandler?.DrawDoorInstances(sb, origin);
        }

        if (_renderState.ShowContours && _contour is not null)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            _contour.Draw(sb, _world, origin, _tileSize);
            sb.End();
        }

        _debugOverlay?.DrawCollisionDebug(sb, origin, _renderState.Collision != ComponentRenderMode.Invisible,
            _renderState.Collision != ComponentRenderMode.Invisible && _renderState.ShowCollisionDiagnostics);
        _debugOverlay?.DrawLosDebug(sb, origin, _renderState.Los != ComponentRenderMode.Invisible);
        _debugOverlay?.DrawTileDurability(sb, origin, _showCellDebug, _debugViewLayer);

        if (underground)
        {
            if (_renderState.Environment != ComponentRenderMode.FullGraphics)
                _debugOverlay?.DrawStructureHoverOutline(sb, origin, map, _hoverTile);
            _debugOverlay?.DrawStructureInfoPanel(sb, map, _hoverTile);
            if (_renderState.Environment != ComponentRenderMode.FullGraphics)
                _debugOverlay?.DrawTileLegend(sb);
        }

        if (_renderState.ShowTileCoords)
        {
            _debugOverlay?.DrawSegmentLabels(sb, origin);
            _debugOverlay?.DrawTileCoordinates(sb, origin, map);
        }

        DrawSeveredLimbs(sb);
        DrawFloatingTexts(sb);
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
        _browserButtonStyle = tbStyle;

        var walkTuningPanel = new Table();
        walkTuningPanel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 140)));
        walkTuningPanel.Pad(8);
        walkTuningPanel.Defaults().Left();
        walkTuningPanel.Add(new Label("Walk Tuning", _fontSmallStyle).SetFontColor(Color.Gold)).Left();
        walkTuningPanel.Row().SetPadTop(4);

        var sliderStyle = skin.Get<SliderStyle>();

        AddWalkTuningSliderRow(
            walkTuningPanel,
            sliderStyle,
            "RefSpeed",
            1f,
            20f,
            0.1f,
            Rendering.Animation.CreatureAnimationController.ReferenceSpeedTilesPerSecond,
            v => v.ToString("0.0"),
            value => Rendering.Animation.CreatureAnimationController.ReferenceSpeedTilesPerSecond = value,
            _ => { });

        AddWalkTuningSliderRow(
            walkTuningPanel,
            sliderStyle,
            "StrideAmp",
            0f,
            1f,
            0.01f,
            Rendering.Animation.CreatureAnimationController.StrideAmplitude,
            v => v.ToString("0.00"),
            value => Rendering.Animation.CreatureAnimationController.StrideAmplitude = value,
            _ => { });

        AddWalkTuningSliderRow(
            walkTuningPanel,
            sliderStyle,
            "BobAmp",
            0f,
            1f,
            0.01f,
            Rendering.Animation.CreatureAnimationController.BobAmplitude,
            v => v.ToString("0.00"),
            value => Rendering.Animation.CreatureAnimationController.BobAmplitude = value,
            _ => { });

        // ===== TOP-CENTRE: Walk tuning (always) =====
        var topCenterWalk = _hudStage.AddElement(new Table());
        topCenterWalk.SetFillParent(true);
        topCenterWalk.Top().Pad(20);
        topCenterWalk.SetTouchable(Touchable.ChildrenOnly);
        topCenterWalk.Add(walkTuningPanel).Center().SetMinWidth(300);

        // ===== TOP-CENTRE: Dungeon Info Panel (Phase 11) =====
        var session = _sessionController.Session;
        if (session.DungeonScenarios.Count > 0)
        {
            var topCentre = _hudStage.AddElement(new Table());
            topCentre.SetFillParent(true);
            // Sit below walk tuning so the two panels do not overlap.
            topCentre.Top().PadTop(175).PadLeft(20).PadRight(20);
            topCentre.SetTouchable(Touchable.ChildrenOnly);

            _dungeonInfoPanel = new Table();
            _dungeonInfoPanel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 128)));
            _dungeonInfoPanel.Pad(10);
            _dungeonInfoPanel.Defaults().Left();

            _dungeonInfoPanel.Add(new Label("Dungeon Info", _fontMedStyle).SetFontColor(Color.Green)).Center();
            _dungeonInfoPanel.Row().SetPadTop(4);

            _dungeonNameLabel = new Label("Name: -", _fontSmallStyle);
            _dungeonNameLabel.SetFontColor(Color.Gold);
            _dungeonInfoPanel.Add(_dungeonNameLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(2);

            _dungeonThemeLabel = new Label("Theme: -", _fontSmallStyle);
            _dungeonThemeLabel.SetFontColor(Color.White);
            _dungeonInfoPanel.Add(_dungeonThemeLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(2);

            _dungeonDifficultyLabel = new Label("Difficulty: -", _fontSmallStyle);
            _dungeonDifficultyLabel.SetFontColor(Color.White);
            _dungeonInfoPanel.Add(_dungeonDifficultyLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(2);

            _dungeonObjectiveLabel = new Label("Objective: -", _fontSmallStyle);
            _dungeonObjectiveLabel.SetFontColor(Color.White);
            _dungeonInfoPanel.Add(_dungeonObjectiveLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(2);

            _dungeonStatusLabel = new Label("Status: Not Started", _fontSmallStyle);
            _dungeonStatusLabel.SetFontColor(Color.White);
            _dungeonInfoPanel.Add(_dungeonStatusLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(6);

            _dungeonEnterButton = new TextButton("Enter Dungeon", tbStyle);
            _dungeonEnterButton.OnClicked += _ =>
            {
                if (_surfaceInfoDungeonIndex >= 0 && _sessionController.IsSurfaceMode)
                {
                    _sessionController.EnterDungeonByIndex(_surfaceInfoDungeonIndex);
                    _surfaceInfoDungeonIndex = -1;
                }
            };
            _dungeonEnterButton.SetVisible(false);
            _dungeonInfoPanel.Add(_dungeonEnterButton).Center();

            topCentre.Add(_dungeonInfoPanel).SetMinWidth(350);

            // ── Objectives panel (underground: all entered dungeons) ──
            // Placed in its own top-centre table so it always appears at the top
            // regardless of whether the dungeon info panel is visible.
            var topCentreObjectives = _hudStage.AddElement(new Table());
            topCentreObjectives.SetFillParent(true);
            topCentreObjectives.Top().PadTop(360).PadLeft(20).PadRight(20);
            topCentreObjectives.SetTouchable(Touchable.ChildrenOnly);

            _objectivesPanel = new Table();
            _objectivesPanel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 128)));
            _objectivesPanel.Pad(10);
            _objectivesPanel.Defaults().Left();
            _objectivesPanel.Add(new Label("Objectives", _fontMedStyle).SetFontColor(Color.Cyan)).Center();
            _objectivesPanel.Row().SetPadTop(4);

            foreach (var kvp in session.DungeonScenarios)
            {
                var nameLabel = new Label("", _fontSmallStyle);
                nameLabel.SetFontColor(Color.Gold);
                _objectivesPanel.Add(nameLabel).Left();
                _objectivesPanel.Row().SetPadTop(1);

                var detailLabel = new Label("", _fontSmallStyle);
                detailLabel.SetFontColor(Color.White);
                _objectivesPanel.Add(detailLabel).Left();
                _objectivesPanel.Row().SetPadTop(4);

                _objectiveRows.Add((nameLabel, detailLabel));
            }

            _objectivesPanel.SetVisible(false);
            topCentreObjectives.Add(_objectivesPanel).SetMinWidth(350);
        }

        // ===== CENTRE: Leave Dungeon popup (underground entrance) =====
        {
            var centrePopup = _hudStage.AddElement(new Table());
            centrePopup.SetFillParent(true);
            centrePopup.SetTouchable(Touchable.ChildrenOnly);

            _leaveDungeonPopup = new Table();
            _leaveDungeonPopup.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 180)));
            _leaveDungeonPopup.Pad(16);

            _leaveDungeonPopup.Add(new Label("Dungeon Entrance", _fontMedStyle).SetFontColor(Color.Gold)).Center();
            _leaveDungeonPopup.Row().SetPadTop(8);

            var leaveBtnStyle = skin.Get<TextButtonStyle>();
            var leaveBtn = new TextButton("Leave Dungeon", leaveBtnStyle);
            leaveBtn.OnClicked += _ =>
            {
                if (_sessionController.IsUndergroundMode)
                {
                    _sessionController.TrySurfaceExit();
                    _world = _sessionController.World;
                }
            };
            _leaveDungeonPopup.Add(leaveBtn).Center().SetMinWidth(200).SetMinHeight(40);

            _leaveDungeonPopup.SetVisible(false);
            centrePopup.Add(_leaveDungeonPopup);
        }

        // ===== MIDDLE-LEFT: Dungeon Browser Panel (surface mode) =====
        if (session.DungeonScenarios.Count > 0)
        {
            var leftContainer = _hudStage.AddElement(new Table());
            leftContainer.SetFillParent(true);
            leftContainer.Left();
            leftContainer.SetTouchable(Touchable.ChildrenOnly);

            _dungeonBrowserContainer = new Table();
            _dungeonBrowserContainer.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 128)));
            _dungeonBrowserContainer.Pad(6);
            _dungeonBrowserContainer.Top().Left();

            _dungeonBrowserContainer.Add(new Label("Dungeons", _fontMedStyle).SetFontColor(Color.Gold)).Center().SetExpandX();
            _dungeonBrowserContainer.Row().SetPadTop(4);

            _dungeonBrowserContent = new Table();
            _dungeonBrowserContent.Top().Left();

            var scrollStyle = new ScrollPaneStyle
            {
                Background = new PrimitiveDrawable(new Color(0, 0, 0, 0)),
                VScroll = new PrimitiveDrawable(6f, new Color(60, 60, 60, 180)),
                VScrollKnob = new PrimitiveDrawable(6f, new Color(180, 180, 180, 200))
            };
            var browserScroll = new ScrollPane(_dungeonBrowserContent, scrollStyle);
            browserScroll.SetScrollingDisabled(true, false);
            browserScroll.SetFadeScrollBars(false);
            browserScroll.SetOverscroll(false, false);

            var screenW = Screen.Width;
            var screenH = Screen.Height;
            _dungeonBrowserContainer.Add(browserScroll)
                .SetExpandX().SetFillX()
                .SetMinWidth(screenW * 0.2f)
                .SetMinHeight(screenH * 0.5f - 40);

            _dungeonBrowserContainer.SetVisible(false);
            leftContainer.Add(_dungeonBrowserContainer)
                .SetMinWidth(screenW * 0.2f)
                .SetMinHeight(screenH * 0.5f);
        }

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

        _bloodBar = new StatusBar(new Color(180, 20, 20), _fontSmallStyle);
        statusPanel.Add(_bloodBar).SetMinWidth(300).SetMinHeight(30).Left();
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
        AddStatusInfo(_debugStatusPanel, "F11 - Collision diag (needs F6 collision on)");
        AddStatusInfo(_debugStatusPanel, "F12 - Toggle debug");
        AddStatusInfo(_debugStatusPanel, "D9 (arena) - Toggle particle probe");
        AddStatusInfo(_debugStatusPanel, "Esc - Back to lobby");

        // Debug panel is NOT added to statusPanel initially — F12 toggle handles add/remove.

        topRight.Add(statusPanel);

        // ===== BOTTOM-RIGHT: Back to Lobby (arena adds Quit Fight beside this row) =====
        _bottomRightHud = _hudStage.AddElement(new Table());
        _bottomRightHud.SetFillParent(true);
        _bottomRightHud.Bottom().Right().Pad(20);
        _bottomRightHud.SetTouchable(Touchable.ChildrenOnly);

        _backButton = new AtlasTextButton("Back to Lobby", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        _backButton.OnClicked += _ => _backToDungeonGen();
        _bottomRightHud.Add(_backButton).SetMinWidth(180).SetMinHeight(40);

        // ===== DEBUG WINDOW (hidden by default) =====
        SetupDebugWindow(skin, tbStyle, checkBoxStyle);

        // ===== LIMB INSPECTOR PANEL (hidden until Delete toggles UI; hotkeys still when creatures drawn) =====
        _limbInspectorPanel = new Rendering.LimbInspectorPanel();
        _limbInspectorPanel.AddToStage(_hudStage!, checkBoxStyle);

        // ===== INVENTORY POPUP (hidden by default, toggled with I key) =====
        _inventoryPopup = new InventoryPopupPanel(
            _characterService,
            _definitionStore,
            _derivedStatsService,
            _fontSmallStyle,
            _fontMedStyle,
            _forgeAtlas,
            (GameSkin)skin,
            getPickedUpLimbs: () => _pickupHandler?.PickedUpLimbs ?? Array.Empty<DroppedLimb>(),
            getWornItems: GetWornInventoryItems,
            dropItemAction: DropInventoryItemAsync,
            dropMaterialAction: DropInventoryMaterialAsync,
            dropBodyPartAction: DropInventoryBodyPartAsync,
            equipItemAction: EquipInventoryItemAsync,
            unequipItemAction: UnequipInventoryItemAsync,
            isItemEquipped: IsInventoryItemEquipped);
        _inventoryPopup.AddToStage(_hudStage!);

        // ===== COMPACT COMBAT CONDITION PANEL =====
        // Use 28pt labels (was 22) for readability; clone TextButtonStyle so silhouette tint drawables are not shared with other HUD buttons.
        var compactCombatTextButtonStyle = tbStyle.Clone();
        if (_fontMedStyle.Font is not null)
            compactCombatTextButtonStyle.Font = _fontMedStyle.Font;

        var detailIconTexture = TryLoadTexture("Images/UI/Icons/detail_icon");
        var bloodIconTexture = TryLoadTexture("Images/UI/Icons/blood_icon");
        var recentHitIconTexture = TryLoadTexture("Images/UI/Icons/recent_hit_icon");
        var warningsIconTexture = TryLoadTexture("Images/UI/Icons/internal_warnings_icon");
        var penaltiesIconTexture = TryLoadTexture("Images/UI/Icons/active_penalties_icon");

        _compactCombatConditionPanel = new Rendering.CompactCombatConditionPanel(
            _fontMedStyle,
            _fontMedStyle,
            compactCombatTextButtonStyle,
            detailIconTexture,
            bloodIconTexture,
            recentHitIconTexture,
            warningsIconTexture,
            penaltiesIconTexture,
            checkBoxStyle,
            TryLoadTexture,
            OnApplyBodyPartWoundAction);
        _compactCombatConditionPanel.AddToStage(_hudStage!);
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

    private void AddWalkTuningSliderRow(
        Table parent,
        SliderStyle sliderStyle,
        string labelText,
        float min,
        float max,
        float step,
        float initialValue,
        Func<float, string> formatter,
        Action<float> onChanged,
        Action<Label> captureValueLabel)
    {
        var row = new Table();
        row.Defaults().Left();

        row.Add(new Label(labelText, _fontSmallStyle).SetFontColor(Color.LightGray))
            .Width(80)
            .Left()
            .SetPadRight(6);

        var slider = new Slider(min, max, step, false, sliderStyle);
        slider.SetValue(initialValue);
        row.Add(slider).Width(180).Left().SetPadRight(6);

        var valueLabel = new Label(formatter(initialValue), _fontSmallStyle);
        valueLabel.SetFontColor(Color.Yellow);
        row.Add(valueLabel).Width(45).Left();
        captureValueLabel(valueLabel);

        slider.OnChanged += value =>
        {
            onChanged(value);
            valueLabel.SetText(formatter(value));
        };

        parent.Add(row).Left();
        parent.Row().SetPadTop(2);
    }

    private static void UpdateToggleLabel(Label? label, bool enabled)
    {
        if (label is null) return;
        label.SetText(enabled ? "ON" : "OFF");
        label.SetFontColor(enabled ? Color.LightGreen : Color.Gray);
    }

    private bool IsMouseOverHud()
    {
        if (_hudStage is null) return false;
        var mousePos = _hudStage.GetMousePosition();
        var stageCoords = _hudStage.ScreenToStageCoordinates(mousePos);
        return _hudStage.Hit(stageCoords) is not null;
    }

    private void UpdateHudLabels()
    {
        _mapInfoValue?.SetText($"{_world.Map.Width}x{_world.Map.Height} | {_tileSize:F0}px");
        UpdateToggleLabel(_contoursValue, _renderState.ShowContours);
        UpdateToggleLabel(_maskValue, _renderState.ShowContourMask);
        UpdateToggleLabel(_distFieldValue, _renderState.ShowDistanceField);
        UpdateToggleLabel(_floorValue, _renderState.ShowFloor);
        UpdateToggleLabel(_intWallsValue, _renderState.ShowInteriorWalls);
        UpdateToggleLabel(_extWallsValue, _renderState.ShowExteriorWalls);
        UpdateToggleLabel(_playerValue, _renderState.ShowPlayer);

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
        var gfxSuffix = _renderState.Environment == ComponentRenderMode.FullGraphics ? " [GFX]" : " [DBG]";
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
        UpdateBloodHud();
        UpdateCompactCombatConditionHud();

        // Lifeforce, Encumbrance, Essence display
        UpdateLifeforceHud();
        UpdateEncumbranceHud();
        UpdateEssenceHud();

        // Weapon condition display
        UpdateWeaponConditionHud();

        // Character attributes display
        UpdateCharacterAttributesHud();

        if (_renderState.ShowDebugPanel)
        {
            var layerInfo = GetDebugLayerInfo();
            _debugLayerInfoLabel?.SetText(string.Join("\n", layerInfo));
            RefreshDebugLog();
        }

        UpdateDungeonInfoHud();
    }

    /// <summary>
    /// Updates the dungeon info HUD panel with the current scenario's data.
    /// Underground: shows the objectives panel listing all entered dungeons.
    /// Surface: shows the single dungeon detail panel for the clicked entry.
    /// </summary>
    private void UpdateDungeonInfoHud()
    {
        if (_dungeonInfoPanel is null) return;

        var session = _sessionController.Session;

        if (_sessionController.IsUndergroundMode)
        {
            // Hide the single-dungeon surface panel; show the objectives list
            _dungeonInfoPanel.SetVisible(false);
            _dungeonBrowserContainer?.SetVisible(false);
            _leaveDungeonPopup?.SetVisible(_sessionController.IsOnDungeonEntrance);
            if (_objectivesPanel is null) return;

            if (_enteredDungeonIndices.Count == 0)
            {
                _objectivesPanel.SetVisible(false);
                return;
            }

            _objectivesPanel.SetVisible(true);

            // Update each row — one per entered dungeon (ordered by entry time)
            for (var i = 0; i < _objectiveRows.Count && i < _enteredDungeonIndices.Count; i++)
            {
                var dungeonIdx = _enteredDungeonIndices[i];
                var (nameLabel, detailLabel) = _objectiveRows[i];

                if (!session.DungeonScenarios.TryGetValue(dungeonIdx, out var sc))
                    continue;

                nameLabel.SetText($"{sc.DungeonName} - {sc.Objective.DisplayText}");

                var stateText = sc.Objective.State switch
                {
                    ObjectiveState.NotStarted => "Not Started",
                    ObjectiveState.InProgress => "In Progress",
                    ObjectiveState.Completed => "Completed",
                    _ => "Unknown"
                };
                detailLabel.SetText(stateText);
                detailLabel.SetFontColor(
                    sc.Objective.State == ObjectiveState.Completed ? Color.LimeGreen : Color.White);

                nameLabel.SetVisible(true);
                detailLabel.SetVisible(true);
            }

            // Hide unused rows
            for (var i = _enteredDungeonIndices.Count; i < _objectiveRows.Count; i++)
            {
                _objectiveRows[i].Name.SetVisible(false);
                _objectiveRows[i].Detail.SetVisible(false);
            }
        }
        else if (_sessionController.IsSurfaceMode)
        {
            // Hide objectives list; show single dungeon detail for clicked entry
            _objectivesPanel?.SetVisible(false);
            _leaveDungeonPopup?.SetVisible(false);

            // Show and refresh dungeon browser panel
            if (_dungeonBrowserContainer is not null)
            {
                _dungeonBrowserContainer.SetVisible(true);
                RefreshDungeonBrowserButtons(session);
            }

            if (_surfaceInfoDungeonIndex < 0 || !session.DungeonScenarios.TryGetValue(_surfaceInfoDungeonIndex, out var scenario))
            {
                _dungeonInfoPanel.SetVisible(false);
                return;
            }

            _dungeonInfoPanel.SetVisible(true);
            _dungeonNameLabel?.SetText(scenario.DungeonName);
            _dungeonThemeLabel?.SetText($"Theme: {scenario.Theme.ToDisplayName()}");
            _dungeonDifficultyLabel?.SetText($"Difficulty: {scenario.Difficulty}");
            _dungeonObjectiveLabel?.SetText($"Objective: {scenario.Objective.DisplayText}");

            var stateText = scenario.Objective.State switch
            {
                ObjectiveState.NotStarted => "Not Started",
                ObjectiveState.InProgress => "In Progress",
                ObjectiveState.Completed => "Completed",
                _ => "Unknown"
            };
            _dungeonStatusLabel?.SetText($"Status: {stateText}");
            _dungeonStatusLabel?.SetFontColor(
                scenario.Objective.State == ObjectiveState.Completed ? Color.LimeGreen : Color.White);

            _dungeonEnterButton?.SetVisible(true);
        }
        else
        {
            _dungeonInfoPanel.SetVisible(false);
            _objectivesPanel?.SetVisible(false);
            _leaveDungeonPopup?.SetVisible(false);
            _dungeonBrowserContainer?.SetVisible(false);
        }
    }

    /// <summary>
    /// Rebuilds the dungeon browser button list when the number of dungeons changes.
    /// Each button teleports the player to the corresponding dungeon entrance on the surface.
    /// </summary>
    private void RefreshDungeonBrowserButtons(GameSession session)
    {
        if (_dungeonBrowserContent is null || _browserButtonStyle is null) return;

        var digState = _sessionController.CurrentDigState;
        var entries = digState?.SurfaceEntryPositions;
        var entryCount = entries?.Count ?? 0;

        if (entryCount == _lastBrowserDungeonCount) return;
        _lastBrowserDungeonCount = entryCount;

        _dungeonBrowserContent.ClearChildren();
        _dungeonBrowserButtons.Clear();

        if (entries is null || entries.Count == 0) return;

        var addedIndices = new HashSet<int>();
        foreach (var entry in entries)
        {
            if (!addedIndices.Add(entry.DungeonIndex)) continue;

            var dungeonName = session.DungeonScenarios.TryGetValue(entry.DungeonIndex, out var sc)
                ? sc.DungeonName
                : $"Dungeon {entry.DungeonIndex}";

            var capturedIndex = entry.DungeonIndex;
            var btn = new TextButton(dungeonName, _browserButtonStyle);
            btn.OnClicked += _ =>
            {
                if (_sessionController.IsSurfaceMode)
                {
                    _sessionController.TeleportToDungeonSurface(capturedIndex);
                    _world = _sessionController.World;
                    _surfaceInfoDungeonIndex = capturedIndex;
                }
            };

            _dungeonBrowserContent.Add(btn).SetExpandX().SetFillX().Pad(2);
            _dungeonBrowserContent.Row();
            _dungeonBrowserButtons.Add((btn, capturedIndex));
        }
    }

    /// <summary>
    /// Callback fired when a dungeon objective is completed (boss killed).
    /// Triggers the completion overlay timer and adds a completion record to the character.
    /// </summary>
    private void OnDungeonObjectiveCompleted(DungeonScenario scenario)
    {
        _completionOverlayTimer = CompletionOverlayDuration;

        // Add completion record to the player's character
        var character = _characterService.GetCurrentCharacter();
        if (character is not null)
        {
            character.CompletedDungeons.Add(new DungeonCompletionRecord
            {
                DungeonName = scenario.DungeonName,
                CompletedAtUtc = DateTime.UtcNow,
                Difficulty = scenario.Difficulty,
                BossName = scenario.BossName ?? "",
                BossStrength = scenario.BossStrength
            });
        }
    }

    private void OnCombatResolved(CombatHitOutcome outcome, CombatTarget target, CombatSource source)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return;

        if (target.Target.Id == character.Id)
        {
            _lastPlayerCombatOutcome = outcome;
        }
    }

    private string ResolvePlayerSpeciesId()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null || string.IsNullOrWhiteSpace(character.SpeciesId))
            return string.Empty;
        return character.SpeciesId;
    }

    private DropActorContext GetPlayerDropContext(string sourceSpeciesId = "player")
    {
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerSeg = _world.Player.Position.Segment;
        var absX = (float)(playerSeg.SegX * segSize + _world.Player.X);
        var absY = (float)(playerSeg.SegY * segSize + _world.Player.Y);
        var playerAbsZ = (long)Math.Round(_sessionController.ZSlice * segSize);
        var depth = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(playerAbsZ) ?? 0;
        return new DropActorContext(absX, absY, depth, 0, sourceSpeciesId);
    }

    private WorldDropService? GetOrCreateDropService()
    {
        if (_worldDropService is not null)
            return _worldDropService;

        if (_monsterService is null)
            return null;

        var resourceSink = _sessionController.CurrentDigState?.ResourceChunks ?? _fallbackDroppedResourceChunks;
        var placedSink = _sessionController.CurrentDigState?.PlacedObjects ?? _fallbackPlacedObjects;
        _worldDropService = new WorldDropService(_monsterService.DroppedItemSink, resourceSink, placedSink);
        _monsterService.WorldDropService = _worldDropService;
        return _worldDropService;
    }

    private IReadOnlyList<ItemInstance> GetWornInventoryItems()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null || character.BodyParts.Count == 0)
            return Array.Empty<ItemInstance>();

        var wornIds = new HashSet<EntityId>();
        foreach (var bodyPart in character.BodyParts)
            foreach (var worn in bodyPart.WornItems)
                wornIds.Add(worn.ItemId);

        if (wornIds.Count == 0)
            return Array.Empty<ItemInstance>();

        var items = _characterService.GetInventoryItems(character);
        var wornItems = new List<ItemInstance>();
        foreach (var item in items)
        {
            if (wornIds.Contains(item.ItemId))
                wornItems.Add(item);
        }

        return wornItems;
    }

    private Task<bool> DropInventoryItemAsync(ItemInstance item)
    {
        var character = _characterService.GetCurrentCharacter();
        var dropService = GetOrCreateDropService();
        if (character is null || dropService is null)
            return Task.FromResult(false);

        if (character.MainHandItemId == item.ItemId)
        {
            _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                new UnequipItemCommand(character.Id, ItemId: item.ItemId));
        }

        foreach (var bodyPart in character.BodyParts)
            bodyPart.RemoveWornItemsByItemId(item.ItemId);

        // Remove from inventory ownership directly; these generated/equipped items are not
        // guaranteed to be inside an item-compartment container.
        character.RemoveOwnedItem(item.ItemId);
        dropService.DropItem(item, GetPlayerDropContext(character.SpeciesId));
        return Task.FromResult(true);
    }

    private Task<bool> DropInventoryMaterialAsync(MaterialSummary summary)
    {
        var character = _characterService.GetCurrentCharacter();
        var dropService = GetOrCreateDropService();
        if (character is null || dropService is null)
            return Task.FromResult(false);

        var chunks = character.GetChunksByMaterial(summary.MaterialId).ToList();
        foreach (var chunk in chunks)
        {
            character.RemoveResourceChunk(chunk.Id);
            dropService.DropResourceChunk(chunk, GetPlayerDropContext("material"));
        }

        return Task.FromResult(chunks.Count > 0);
    }

    private Task<bool> DropInventoryBodyPartAsync(DroppedLimb limb)
    {
        if (_pickupHandler is null)
            return Task.FromResult(false);

        var picked = _pickupHandler.PickedUpLimbs;
        for (var i = 0; i < picked.Count; i++)
        {
            var candidate = picked[i];
            if (!ReferenceEquals(candidate, limb) &&
                (candidate.PartType != limb.PartType || Math.Abs(candidate.Mass - limb.Mass) > 0.0001))
            {
                continue;
            }

            var success = _pickupHandler.DropPickedUpLimb(i, GetPlayerDropContext("player"));
            return Task.FromResult(success);
        }

        return Task.FromResult(false);
    }

    private bool IsInventoryItemEquipped(ItemInstance item)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return false;

        if (character.MainHandItemId == item.ItemId)
            return true;

        foreach (var bodyPart in character.BodyParts)
        {
            foreach (var worn in bodyPart.WornItems)
            {
                if (worn.ItemId == item.ItemId)
                    return true;
            }
        }

        return false;
    }

    private Task<bool> EquipInventoryItemAsync(ItemInstance item)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return Task.FromResult(false);

        var hasCoverageRows = item.ArmourCoverage is { Count: > 0 };
        BodyPartType? boundBodyPartType = null;
        if (_definitionStore is not null &&
            item.Parts.TryGetValue(item.RootPartId, out var rootPartForBinding) &&
            ArmourPartEquipBinding.TryResolveBodyPartType(rootPartForBinding.DefinitionId, out var resolvedType))
        {
            boundBodyPartType = resolvedType;
        }

        // Wearable armour uses body-part slots; anything else uses main-hand hold.
        // Crafted armour may omit IsWearable / ArmourCoverage until first equip — infer from root part def.
        var useBodyPartArmourPath = hasCoverageRows || boundBodyPartType.HasValue;

        if (!useBodyPartArmourPath)
        {
            if (character.MainHandItemId.HasValue)
            {
                _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                    new UnequipItemCommand(character.Id, ItemId: character.MainHandItemId.Value));
            }

            var result = _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                new EquipItemCommand(character.Id, item.ItemId));
            return Task.FromResult(result.Success);
        }

        foreach (var bodyPart in character.BodyParts)
            bodyPart.RemoveWornItemsByItemId(item.ItemId);

        var successCount = 0;
        var materialCategory = ResolveWearMaterialCategory(item);
        var speciesDef = _speciesDefinitionService?.GetDefinition(character.SpeciesId);
        var wearCapabilities = speciesDef?.WearCapabilities;
        var equipService = new EquipService();
        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(equipService);
        var coverageBuilder = _definitionStore is not null ? new ArmourCoverageBuilder(_definitionStore) : null;

        if (hasCoverageRows)
        {
            // Snapshot coverage rows — BuildCoverage mutates item.ArmourCoverage while iterating.
            var coverageRows = item.ArmourCoverage!.ToList();
            foreach (var coverage in coverageRows)
            {
                var target = character.BodyParts.FirstOrDefault(bp => bp.ComponentId == coverage.BodyPartId);
                if (target is null || target.IsSevered)
                    continue;

                var result = equipService.Equip(
                    target,
                    item.ItemId,
                    coverage.ItemPartId,
                    materialCategory,
                    wearCapabilities);
                if (result.Success)
                {
                    if (coverageBuilder is not null)
                        coverageBuilder.BuildCoverage(item, target);
                    successCount++;
                }
            }
        }
        else if (boundBodyPartType.HasValue &&
                 item.Parts.TryGetValue(item.RootPartId, out var rootPart))
        {
            var target = character.BodyParts.FirstOrDefault(bp =>
                bp.PartType == boundBodyPartType.Value &&
                !bp.IsSevered &&
                bp.ParentBodyPartId is null);
            if (target is not null)
            {
                var result = equipService.Equip(
                    target,
                    item.ItemId,
                    rootPart.ComponentId,
                    materialCategory,
                    wearCapabilities);
                if (result.Success)
                {
                    if (coverageBuilder is not null)
                        coverageBuilder.BuildCoverage(item, target);
                    item.IsWearable = true;
                    successCount++;
                }
            }
        }

        return Task.FromResult(successCount > 0);
    }

    private Task<bool> UnequipInventoryItemAsync(ItemInstance item)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return Task.FromResult(false);

        if (character.MainHandItemId == item.ItemId)
        {
            var result = _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                new UnequipItemCommand(character.Id, ItemId: item.ItemId));
            if (result.Success)
                return Task.FromResult(true);
        }

        var removed = false;
        foreach (var bodyPart in character.BodyParts)
        {
            if (bodyPart.RemoveWornItemsByItemId(item.ItemId) > 0)
                removed = true;
        }

        return Task.FromResult(removed);
    }

    private string ResolveWearMaterialCategory(ItemInstance item)
    {
        if (_definitionStore is not null &&
            item.Parts.TryGetValue(item.RootPartId, out var rootPart) &&
            _definitionStore.TryGetMaterial(rootPart.MaterialId, out var matDef))
        {
            return matDef.CategoryGroup switch
            {
                MaterialCategoryGroup.LightLayer => "Cloth",
                MaterialCategoryGroup.MediumLayer => "Leather",
                MaterialCategoryGroup.HeavyLayer => "Metal",
                _ => "Metal"
            };
        }

        return "Metal";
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
        _severedLimbMgr.OnLanded ??= (worldX, worldY, depthLevel, dungeonIndex, partType, mass, bloodVolumeLitres, bloodColorPacked) =>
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
        catch (System.IO.IOException ex)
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

    private void UpdateCompactCombatConditionHud()
    {
        if (_compactCombatConditionPanel is null || _compactConditionSnapshotBuilder is null)
            return;

        if (!_compactCombatConditionPanel.IsHudVisible)
            return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return;

        SpeciesDefinition? speciesDefinition = null;
        if (!string.IsNullOrWhiteSpace(character.SpeciesId))
            speciesDefinition = _speciesDefinitionService?.GetDefinition(character.SpeciesId);

        var snapshot = _compactConditionSnapshotBuilder.Build(
            character,
            _lastPlayerCombatOutcome,
            speciesDefinition);
        _compactCombatConditionPanel.UpdateSnapshot(snapshot, Time.DeltaTime);
    }

    private void OnApplyBodyPartWoundAction(EntityId bodyPartId, CompactCombatConditionPanel.WoundAction action)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null || character.IsDead || !character.IsActive || character.BodyParts.Count == 0)
            return;

        var part = character.BodyParts.FirstOrDefault(p => p.ComponentId == bodyPartId);
        if (part is null || _combatService is null)
            return;

        var partMass = Math.Max(part.Mass, 0.01);
        AttackDefinition attack;
        switch (action)
        {
            case CompactCombatConditionPanel.WoundAction.Cut:
                attack = new AttackDefinition
                {
                    RawDamage = partMass * 0.2,
                    StrikeIntensity = partMass * 0.25,
                    WeaponSurfaceHardness = 2.0,
                    WeaponType = WeaponType.Slashing,
                    WeaponMass = 0.9,
                    WeaponContactVolume = 0.00002
                };
                break;
            case CompactCombatConditionPanel.WoundAction.Wound:
                attack = new AttackDefinition
                {
                    RawDamage = partMass * 0.7,
                    StrikeIntensity = partMass * 0.75,
                    WeaponSurfaceHardness = 2.6,
                    WeaponType = WeaponType.Slashing,
                    WeaponMass = 1.2,
                    WeaponContactVolume = 0.00002
                };
                break;
            case CompactCombatConditionPanel.WoundAction.Severe:
                // Uses very high slashing force so this follows normal severance processing
                // while still reliably crossing sever thresholds after armour reduction.
                attack = new AttackDefinition
                {
                    RawDamage = 100,
                    StrikeIntensity = partMass * 20.0,
                    WeaponSurfaceHardness = 4.0,
                    WeaponType = WeaponType.Slashing,
                    WeaponMass = 2.0,
                    WeaponContactVolume = 0.00001
                };
                break;
            default:
                return;
        }

        SpeciesDefinition? speciesDefinition = null;
        if (!string.IsNullOrWhiteSpace(character.SpeciesId))
            speciesDefinition = _speciesDefinitionService?.GetDefinition(character.SpeciesId);

        var target = new CombatTarget
        {
            Target = character,
            Attack = attack,
            ForcedHitLocation = part
        };
        var source = CombatSource.FromCreature(character.Id, "Debug Wound Action");
        _combatService.ResolveCombat(target, source, speciesDefinition);
        UpdateCompactCombatConditionHud();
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

    private void UpdateBloodHud()
    {
        if (_bloodBar is null) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _bloodBar.SetValue(0f).SetLabel("Blood: -");
            return;
        }

        var ratio = (float)character.Blood.BloodRatio;
        var current = character.Blood.CurrentVolume;
        var total = character.Blood.TotalVolume;

        _bloodBar.SetValue(ratio);
        _bloodBar.SetLabel($"Blood: {current:F2}L / {total:F2}L");
        _bloodBar.SetFillColor(new Color(180, 20, 20));
        _bloodBar.SetFlashing(ratio < 0.25f, Color.DarkRed);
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
            var wielder = (ICreatureStats)character;
            var allItemIds = new List<EntityId>();
            if (character.MainHandItemId is { } heldId)
                allItemIds.Add(heldId);
            allItemIds.AddRange(character.OwnedItemIds);

            foreach (var itemId in allItemIds.Distinct())
            {
                var item = _characterService.GetItem(itemId);
                if (item is null) continue;
                var stats = _derivedStatsService.ComputeItem(item, wielder, _definitionStore);
                totalMass += stats.TotalMass;
            }
        }

        // Resource chunks: sum mass directly
        foreach (var chunk in character.ResourceChunks.Values)
        {
            totalMass += chunk.Mass;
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

        var weaponId = character.MainHandItemId;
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
    // ShowNoWeaponMessage, HandleMineResult ? moved to MiningSwingHandler.cs

    /// <summary>
    /// Ticks down floating text lifetimes and removes expired entries.
    /// </summary>
    private void ShowFloatingMessage(string message, float yRatio = 0.35f)
        => _floatingTextMgr.Spawn(message,
            new Vector2(Screen.Width * 0.5f, Screen.Height * yRatio), lifetime: 1.2f);

    private void UpdateFloatingTexts() => _floatingTextMgr.Update();

    /// <summary>
    /// Draws active floating damage text on screen.
    /// </summary>
    private void DrawFloatingTexts(SpriteBatch sb) => _floatingTextMgr.Draw(sb);

    /// <summary>
    /// Draws active severed limb projectiles on screen.
    /// </summary>
    private void DrawSeveredLimbs(SpriteBatch sb)
    {
        if (_severedLimbMgr.Projectiles.Count == 0)
            return;

        sb.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.PointClamp);
        _severedLimbMgr.Draw(sb, _renderState.IsCreatureDebugMode);
        sb.End();
    }

    private void DrawCompletionOverlay(SpriteBatch sb)
    {
        DrawSwingModeOverlay(sb);

        if (_completionOverlayTimer <= 0f || _font is null)
            return;

        var alpha = _completionOverlayTimer <= CompletionFadeStart
            ? _completionOverlayTimer / CompletionFadeStart
            : 1f;

        var text = "Dungeon Completed!";
        var size = _font.MeasureString(text);
        var scale = 3f;
        var vp = Core.GraphicsDevice.Viewport;
        var pos = new Vector2(
            (vp.Width - size.X * scale) * 0.5f,
            (vp.Height - size.Y * scale) * 0.5f);

        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.DrawString(_font, text, pos + Vector2.One * 2f, Color.Black * alpha * 0.5f,
            0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.DrawString(_font, text, pos, Color.LimeGreen * alpha,
            0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.End();
    }

    private void DrawSwingModeOverlay(SpriteBatch sb)
    {
        if (_font is null)
            return;

        var character = _characterService.GetCurrentCharacter();
        var weaponName = "Unarmed";
        if (character?.MainHandItemId is { } weaponId)
        {
            var item = _characterService.GetItem(weaponId);
            if (!string.IsNullOrWhiteSpace(item?.Name))
                weaponName = item.Name;
        }

        var swingText = _playerSelectedAttackId switch
        {
            AttackId.Side => "Side",
            AttackId.Whirl => "Whirl",
            _ => "Forward"
        };
        var text = $"Weapon: {weaponName}  Swing: {swingText}";
        var pos = new Vector2(20f, 20f);

        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.DrawString(_font, text, pos + Vector2.One, Color.Black * 0.6f);
        sb.DrawString(_font, text, pos, Color.LightCyan);
        sb.End();
    }

    private void TryCyclePlayerSwingType(int scrollDelta, bool popupOpen)
    {
        if (popupOpen || scrollDelta == 0 || IsMouseOverHud())
            return;
        if (_sessionController.IsUndergroundMode || _sessionController.IsSurfaceMode)
            return;

        _playerSelectedAttackId = scrollDelta > 0
            ? CycleAttackIdForward(_playerSelectedAttackId)
            : CycleAttackIdBackward(_playerSelectedAttackId);
    }

    /// <summary>Forward -&gt; Side -&gt; Whirl -&gt; Forward.</summary>
    private static AttackId CycleAttackIdForward(AttackId current) =>
        current switch
        {
            AttackId.Forward => AttackId.Side,
            AttackId.Side => AttackId.Whirl,
            _ => AttackId.Forward
        };

    /// <summary>Reverse of <see cref="CycleAttackIdForward"/>.</summary>
    private static AttackId CycleAttackIdBackward(AttackId current) =>
        current switch
        {
            AttackId.Forward => AttackId.Whirl,
            AttackId.Side => AttackId.Forward,
            _ => AttackId.Side
        };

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

        _tileRenderer?.DrawNeighborSegments(sb, origin);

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
        if (_combatService is not null)
            _combatService.CombatResolved -= OnCombatResolved;
        base.Unload();
    }


    /// <summary>
    /// Ticks severed limb blood drain, updates pool sizes, and adjusts particle emitter rates.
    /// </summary>
    private void TickLimbBloodDrain(float deltaTime)
    {
        var drainResults = _limbDrainService.Update(deltaTime);
        _bloodPoolMgr.Update(drainResults);

        foreach (var result in drainResults)
        {
            if (!_bloodDripEmitters.TryGetValue(result.LimbObjectId, out var entry))
                continue;

            var currentFlowRate = result.LitresLostThisTick / Math.Max(deltaTime, 0.0001f);
            BloodDripEmitterFactory.UpdateDrainRate(entry.Config, currentFlowRate);

            if (result.RemainingRatio <= 0.0)
            {
                entry.Emitter.PauseEmission();
                entry.Emitter.OnAllParticlesExpired += e =>
                {
                    e.Entity?.Destroy();
                };
                _bloodDripEmitters.Remove(result.LimbObjectId);
            }
        }
    }

    /// <summary>
    /// Updates wound-based drip emitters for all bleeding creatures (monsters + player).
    /// Combines <see cref="MonsterService.BleedSnapshots"/> with the player snapshot
    /// built during <see cref="TickPlayerBleed"/>. Called from <see cref="RenderDungeon"/>
    /// after the follow camera and draw origin are computed so screen positions match the frame draw.
    /// </summary>
    private void TickCreatureDrips(float deltaTime, Vector2 renderOrigin)
    {
        if (_monsterService is null) return;

        var snapshots = new List<CreatureBleedSnapshot>(_monsterService.BleedSnapshots);
        if (_playerBleedSnapshot.HasValue)
            snapshots.Add(_playerBleedSnapshot.Value);

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        Func<float, float, Vector2> worldToScreen = (wx, wy) =>
            DungeonTileScreenMath.WorldTileToScreenPixel(
                wx, wy, seg.SegX, seg.SegY, segSize, _tileSize, renderOrigin);

        _creatureDripMgr.Update(
            snapshots, deltaTime,
            worldToScreen,
            (creatureId, partType, sideIndex, anchorPoint) =>
            {
                if (_tileRenderer is null)
                    return null;
                return _tileRenderer.TryGetCreaturePartScreenAnchor(
                    creatureId, partType, sideIndex, anchorPoint, worldToScreen, out var screenPos)
                    ? screenPos
                    : null;
            },
            name => CreateEntity(name),
            _bloodPoolMgr);
    }

    /// <summary>
    /// Consumes pending hit burst requests from <see cref="MonsterService"/> and spawns
    /// one-shot particle burst emitter entities for each. Entities self-destroy on completion.
    /// </summary>
    private void ConsumeHitBursts(Vector2 renderOrigin)
    {
        if (_monsterService is null) return;

        var bursts = _monsterService.PendingHitBursts;
        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        for (var i = 0; i < bursts.Count; i++)
        {
            var burst = bursts[i];
            var (emitter, _) = BloodHitBurstFactory.Create(
                burst.BloodColorPacked, burst.DamageRatio, burst.WoundType);

            var screen = DungeonTileScreenMath.WorldTileToScreenPixel(
                burst.WorldX, burst.WorldY, seg.SegX, seg.SegY, segSize, _tileSize, renderOrigin);

            var entity = CreateEntity($"blood-burst-{i}");
            entity.Position = screen;
            entity.AddComponent(emitter);
            emitter.RenderLayer = ParticleRenderLayer;
            emitter.Play();

            emitter.OnAllParticlesExpired += e => e.Entity?.Destroy();
        }

        _monsterService.ClearPendingHitBursts();
    }

    /// <summary>
    /// Arena-only particle pipeline probe. Spawns a short wound-drip emitter at the mouse
    /// cursor so blood drip rendering can be verified independently from combat/wound state.
    /// </summary>
    private void SpawnArenaParticleProbe(int mouseX, int mouseY)
    {
        const uint testBloodPacked = 0xA81818FF;
        var (emitter, config) = BloodDripEmitterFactory.CreateForWounds(
            testBloodPacked,
            flowDirX: 0f,
            flowDirY: 1f,
            bleedRateLitresPerSec: 0.12,
            cutCount: 4,
            deepWoundCount: 3);
        // Make the probe finite so repeated clicks don't leave always-on emitters.
        config.Duration = 0.45f;
        var entity = CreateEntity($"arena-particle-probe-{Guid.NewGuid():N}");
        entity.Position = new Vector2(mouseX, mouseY);
        entity.AddComponent(emitter);
        emitter.RenderLayer = ParticleRenderLayer;
        emitter.Play();
        emitter.OnAllParticlesExpired += e => e.Entity?.Destroy();
    }

    /// <summary>
    /// Per-frame wound bleed drain and optional blood trail (shared by dungeon and arena combat).
    /// </summary>
    /// <returns><see langword="true"/> when death was handled and the caller should stop its monster update path.</returns>
    private bool TickPlayerBleed(float deltaTime, float playerAbsX, float playerAbsY, int depthLevel, int currentDungeonIndex)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null || character.IsDead || !character.IsActive || character.BodyParts.Count == 0)
            return false;

        var bleedResult = _playerBleedService.Update(character, deltaTime);
        if (bleedResult.DeathOccurred)
        {
            if (ArenaInterceptDeath())
                return true;

            _ = _characterService.SaveCurrentCharacterAsync();
            _characterService.SetCurrentCharacterLocal(null);
            Core.Scene = new GameOverScene(_backToDungeonGen);
            return true;
        }

        _playerBleedSnapshot = null;
        var playerBleedRate = character.TotalBleedRate;
        if (playerBleedRate > 0.0)
        {
            var totalCuts = 0;
            var totalDeep = 0;
            var hasSeveredStump = false;
            var partBleeds = new List<CreatureBodyPartBleedSnapshot>();
            foreach (var part in character.BodyParts)
            {
                totalCuts += part.CutCount;
                totalDeep += part.DeepWoundCount;
                if (part.IsSevered) hasSeveredStump = true;

                var partBleedRate = part.ActiveBleedRate;
                if (partBleedRate <= 0.0)
                    continue;

                var sourcePart = ResolveBleedSourcePart(character.BodyParts, part);
                partBleeds.Add(new CreatureBodyPartBleedSnapshot(
                    part.ComponentId,
                    part.PartType,
                    part.SideIndex,
                    sourcePart.PartType,
                    sourcePart.SideIndex,
                    playerAbsX,
                    playerAbsY,
                    partBleedRate,
                    part.CutCount,
                    part.DeepWoundCount,
                    part.IsSevered));
            }

            _playerBleedSnapshot = new CreatureBleedSnapshot(
                character.Id, playerAbsX, playerAbsY,
                depthLevel, currentDungeonIndex,
                playerBleedRate, totalCuts, totalDeep, hasSeveredStump,
                character.Blood.BloodColorPacked, partBleeds);
        }

        return false;
    }

    private static BodyPartComponent ResolveBleedSourcePart(
        IReadOnlyList<BodyPartComponent> allParts,
        BodyPartComponent bleedingPart)
    {
        if (!bleedingPart.IsSevered)
            return bleedingPart;

        var parentType = BodyPartHierarchyRules.GetParentType(bleedingPart.PartType);
        while (parentType.HasValue)
        {
            for (var i = 0; i < allParts.Count; i++)
            {
                var candidate = allParts[i];
                if (candidate.IsOrgan)
                    continue;
                if (candidate.SideIndex == bleedingPart.SideIndex
                    && candidate.PartType == parentType.Value
                    && !candidate.IsSevered)
                {
                    return candidate;
                }
            }

            parentType = BodyPartHierarchyRules.GetParentType(parentType.Value);
        }

        return bleedingPart;
    }

    /// <summary>
    /// Spawns monsters for the current depth level (once) and ticks the monster AI.
    /// Applies attack damage from monsters to the player character and checks for death.
    /// </summary>
    private void UpdateMonsters(float deltaTime)
    {
        if (_monsterService is null) return;

        // Arena mode: simplified monster update without dig state / dungeon layout
        if (IsArenaMode)
        {
            UpdateMonstersArena(deltaTime);
            return;
        }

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

        // Resolve the player's Z position to the nearest dungeon level info (index + dungeon)
        var levelInfo = layout.ResolveLevelInfo(playerAbsZ);
        if (levelInfo is null) return;
        var depthLevel = levelInfo.Value.Index;
        var currentDungeonIndex = levelInfo.Value.DungeonIndex;

        // Phase 14: Activate the objective for the entered dungeon (per-dungeon)
        var session = _sessionController.Session;
        DungeonScenario? activeScenario = null;
        if (currentDungeonIndex >= 0
            && session.DungeonScenarios.TryGetValue(currentDungeonIndex, out activeScenario))
        {
            if (_activeDungeonIndex != currentDungeonIndex)
            {
                _activeDungeonIndex = currentDungeonIndex;
                activeScenario.Objective.Activate();
                if (!_enteredDungeonIndices.Contains(currentDungeonIndex))
                    _enteredDungeonIndices.Add(currentDungeonIndex);
            }
        }

        // Wire entity collision callback for player?monster, player?corpse, and player?door-panel
        var playerStrength = _characterService.GetCurrentCharacter()?.Strength ?? 10.0;
        var segOffsetX = (float)(seg.SegX * segSize);
        var segOffsetY = (float)(seg.SegY * segSize);
        var doorInstances = digState?.Doors.AllDoors;
        _world.EntityCollisionCallback = _monsterService.CreatePlayerCollisionResolver(
            playerStrength, depthLevel, segOffsetX, segOffsetY,
            doorInstances, playerAbsZ,
            getPlayerTileHalfExtents: () => TorsoCollisionBounds.GetHalfExtentsOrFallback(_world.Player),
            getPlayerAngleRad: () => _sessionController.FacingAngle,
            playerDungeonIndex: currentDungeonIndex);

        // Spawn monsters for this depth level if we haven't already
        if (!_monstersSpawnedForLevel || depthLevel != _lastSpawnedDepthLevel || currentDungeonIndex != _lastSpawnedDungeonIndex)
        {
            _monstersSpawnedForLevel = true;
            _lastSpawnedDepthLevel = depthLevel;
            _lastSpawnedDungeonIndex = currentDungeonIndex;

            // Try restoring previously saved monsters; only spawn fresh ones
            // if nothing was restored (first visit to this level).
            if (!_monsterService.RestoreFromDigState(digState))
            {
                // Determine boss room exclusion for this level
                int? excludeRoomId = null;
                if (activeScenario is not null)
                {
                    foreach (var kvp in activeScenario.RoomRoles)
                    {
                        if (kvp.Value == RoomType.Boss)
                        {
                            // Only exclude if the boss room is on this level
                            foreach (var room in layout.Rooms)
                            {
                                if (room.Id == kvp.Key && room.LevelIndex == depthLevel)
                                {
                                    excludeRoomId = kvp.Key;
                                    break;
                                }
                            }
                            break;
                        }
                    }
                }

                _monsterService.SpawnForLevel(layout.Rooms, layout.Corridors, depthLevel, excludeRoomId);

                // Create key items for locked doors on this level (spec 1.4).
                if (_definitionStore is not null)
                    _monsterService.SpawnKeysForLevel(digState, layout, depthLevel, _characterService.ItemStorage);
            }

            // Phase 15: Spawn boss if this level contains the boss room for the active scenario
            if (activeScenario is not null && !activeScenario.BossSpawned && !activeScenario.IsCompleted)
            {
                foreach (var kvp in activeScenario.RoomRoles)
                {
                    if (kvp.Value != RoomType.Boss) continue;
                    var bossRoomId = kvp.Key;
                    SphereDungeonLayout.RoomInfo? bossRoom = null;
                    foreach (var room in layout.Rooms)
                    {
                        if (room.Id == bossRoomId && room.LevelIndex == depthLevel)
                        {
                            bossRoom = room;
                            break;
                        }
                    }
                    if (bossRoom is not null)
                    {
                        var boss = _monsterService.SpawnBossForScenario(activeScenario, bossRoom.Value, depthLevel);
                        _monsterRenderer?.EnsureSpeciesLoaded(boss.SpeciesId, boss.SpritePrefix, boss.DeadSpritePath, TryLoadTexture);
                    }
                    break;
                }
            }

            // Ensure all species have their sprites loaded
            if (_monsterRenderer is not null)
            {
                foreach (var m in _monsterService.Monsters)
                {
                    _monsterRenderer.EnsureSpeciesLoaded(m.SpeciesId, m.SpritePrefix, m.DeadSpritePath, TryLoadTexture);
                }
            }
        }

        // Tick monster AI
        var playerDex = _characterService.GetCurrentCharacter()?.Dexterity ?? 10.0;
        var (playerHw, playerHd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(_world.Player);
        var attackers = _monsterService.Update(
            (float)playerAbsX, (float)playerAbsY, depthLevel,
            deltaTime,
            digState.Geometry,
            playerAbsZ,
            playerHw, playerHd, _sessionController.FacingAngle, playerStrength: playerStrength,
            playerDexterity: playerDex,
            doors: digState.Doors,
            digState: digState,
            playerDungeonIndex: currentDungeonIndex);

        // Apply attack damage to player
        var dungeonCtx = new PlayerContext(
            (float)playerAbsX, (float)playerAbsY, playerAbsZ,
            depthLevel, currentDungeonIndex,
            seg.SegX * segSize, seg.SegY * segSize,
            digState.Geometry, digState.Doors, digState);
        ApplyMonsterAttacksToPlayer(attackers, dungeonCtx);
        ProcessMonsterMeleeRunners(dungeonCtx);

        if (TickPlayerBleed(deltaTime, (float)playerAbsX, (float)playerAbsY, depthLevel, currentDungeonIndex))
            return;

        // Update monster renderer animations
        _monsterRenderer?.Update(deltaTime, _monsterService.Monsters);

        // Tick down per-monster swing timers (motion runners sync SwingTimer themselves)
        foreach (var m in _monsterService.Monsters)
        {
            if (m.ActiveMeleeAttack is not null)
                continue;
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
                if (m.DepthLevel != depthLevel || m.DungeonIndex != currentDungeonIndex) continue;

                if (m.FootstepAccum >= FootstepDistanceThreshold)
                {
                    m.FootstepAccum -= FootstepDistanceThreshold;
                    _soundService.PlayAt(GameSoundId.MonsterFootstep, m.X, m.Y);
                }
            }
        }
    }

    /// <summary>
    /// Free-roam left-click melee (not underground/surface dig mode): enforces recovery time,
    /// stamina, and uses injury attack speed for cadence and swing length only — not damage.
    /// </summary>
    private void ProcessFreeRoamPlayerMelee()
    {
        if (_playerMeleeRecoveryRemaining > 0f)
            return;
        if (!_sessionController.TryConsumeStaminaForPlayerMelee())
        {
            _floatingTextMgr.Spawn("Too exhausted!",
                new Vector2(Screen.Width * 0.5f, Screen.Height * 0.42f), lifetime: 1.0f, driftLeft: false);
            return;
        }

        var character = _characterService.GetCurrentCharacter();
        var damage = (float)(character?.BaseDamage ?? 10f);
        var atkSpd = _sessionController.GetPlayerInjuryAttackSpeedMultiplier();
        _playerMeleeRecoveryRemaining = PlayerMeleeBaseRecoverySeconds / MathF.Max(atkSpd, 0.1f);

        _soundService?.Play(GameSoundId.PlayerSwing);

        if (_hoverTile is { } target)
            _sessionController.TryAttackAt(target.X, target.Y, damage);
        else
            _sessionController.TryAttack(damage);

        var hands = Math.Max(1, _playerLimbRenderer?.ParticipatingHandSideIndexes.Count ?? 1);
        var dualExtra = hands > 1;
        var swingVis = SwingMotionDuration.ComputeTotalSeconds(_playerSelectedAttackId, hands, dualExtra)
            / MathF.Max(atkSpd, 0.1f);

        float startFacing = _sessionController.FacingAngle;
        float startAbsX;
        float startAbsY;
        if (IsArenaMode)
        {
            startAbsX = (float)_world.Player.X;
            startAbsY = (float)_world.Player.Y;
        }
        else if (TryGetDungeonContext(out var dctx))
        {
            startAbsX = dctx.PlayerAbsX;
            startAbsY = dctx.PlayerAbsY;
        }
        else
        {
            startAbsX = (float)_world.Player.X;
            startAbsY = (float)_world.Player.Y;
        }

        _playerAttackRunner = new AttackMotionRunner(
            AttackMotionScripts.Get(_playerSelectedAttackId),
            swingVis,
            startFacing,
            startAbsX,
            startAbsY);
        _playerMeleeMotionSample = _playerAttackRunner.Tick(0f);

        _swingAnim.Activate(swingVis, _playerSelectedAttackId);
        _playerLimbRenderer?.PlaySwing(_playerSelectedAttackId);

        // Living targets resolve during AttackMotionRunner ticks; corpses stay instant.
        if (IsArenaMode)
            TryPlayerAttackCorpseCore(damage, GetArenaContext());
        else if (TryGetDungeonContext(out var dungeonCtx))
            TryPlayerAttackCorpseCore(damage, dungeonCtx);
        else
            TryPlayerAttackCorpseCore(damage, GetArenaContext());
    }

    /// <summary>
    /// Attempts a player melee attack on the nearest alive monster.
    /// Delegates combat to Core; applies sound and floating text.
    /// </summary>
    private bool TryPlayerAttackMonster(double damage)
    {
        if (IsArenaMode)
            return TryPlayerAttackMonsterCore(damage, GetArenaContext());

        if (!TryGetDungeonContext(out var ctx)) return false;
        return TryPlayerAttackMonsterCore(damage, ctx);
    }

    /// <summary>
    /// Attempts a player melee attack on the nearest attackable dead monster.
    /// Delegates combat to Core; applies floating text.
    /// When a corpse is destroyed, scatters its carried resource chunks
    /// onto the floor around the corpse position.
    /// </summary>
    private bool TryPlayerAttackCorpse(double damage)
    {
        if (IsArenaMode)
            return TryPlayerAttackCorpseCore(damage, GetArenaContext());

        if (!TryGetDungeonContext(out var ctx)) return false;
        return TryPlayerAttackCorpseCore(damage, ctx);
    }

    // ── Shared combat context ───────────────────────────────────────────

    /// <summary>
    /// Resolved player position and dungeon-specific state used by shared combat methods.
    /// Populated differently for dungeon vs arena so all shared logic below stays identical.
    /// </summary>
    private readonly struct PlayerContext
    {
        /// <summary>Absolute world X coordinate of the player.</summary>
        public readonly float PlayerAbsX;
        /// <summary>Absolute world Y coordinate of the player.</summary>
        public readonly float PlayerAbsY;
        /// <summary>Absolute world Z coordinate of the player.</summary>
        public readonly long PlayerAbsZ;
        /// <summary>Dungeon depth level index (0 for arena).</summary>
        public readonly int DepthLevel;
        /// <summary>Dungeon index used for blood splatter (0 for arena).</summary>
        public readonly int DungeonIndex;
        /// <summary>
        /// Segment tile offset on X — subtracted from world X to get local tile X.
        /// Zero in arena mode (single-segment, no offset).
        /// </summary>
        public readonly double SegOffsetX;
        /// <summary>Segment tile offset on Y.</summary>
        public readonly double SegOffsetY;
        /// <summary>Voxel geometry for collision and line-of-sight (arena uses flat geometry).</summary>
        public readonly CoreGameEngine.Spatial.VoxelGeometryState? Geometry;
        /// <summary>Door manager (null in arena).</summary>
        public readonly CoreGameEngine.Doors.DoorManager? Doors;
        /// <summary>Current dig state (null in arena).</summary>
        public readonly CoreGameEngine.Spatial.CelestialBodyState? DigState;

        public PlayerContext(
            float playerAbsX, float playerAbsY, long playerAbsZ,
            int depthLevel, int dungeonIndex,
            double segOffsetX, double segOffsetY,
            CoreGameEngine.Spatial.VoxelGeometryState? geometry,
            CoreGameEngine.Doors.DoorManager? doors,
            CoreGameEngine.Spatial.CelestialBodyState? digState)
        {
            PlayerAbsX = playerAbsX;
            PlayerAbsY = playerAbsY;
            PlayerAbsZ = playerAbsZ;
            DepthLevel = depthLevel;
            DungeonIndex = dungeonIndex;
            SegOffsetX = segOffsetX;
            SegOffsetY = segOffsetY;
            Geometry = geometry;
            Doors = doors;
            DigState = digState;
        }

        /// <summary>
        /// Converts an absolute world position to screen pixel coordinates.
        /// Works for both dungeon (non-zero segment offset) and arena (offset = 0).
        /// </summary>
        public (float ScreenX, float ScreenY) WorldToScreen(
            double worldX, double worldY, float tileSize, Vector2 cameraPx)
        {
            var sx = (float)((worldX - SegOffsetX) * tileSize - cameraPx.X);
            var sy = (float)((worldY - SegOffsetY) * tileSize - cameraPx.Y - tileSize * 0.5f);
            return (sx, sy);
        }
    }

    /// <summary>
    /// Builds a <see cref="PlayerContext"/> for the current dungeon session.
    /// Returns false (and leaves ctx default) when prerequisites are not met.
    /// </summary>
    private bool TryGetDungeonContext(out PlayerContext ctx)
    {
        ctx = default;
        var digState = _sessionController.CurrentDigState;
        if (digState?.DungeonLayout is null) return false;

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = (float)(seg.SegX * segSize + _world.Player.X);
        var playerAbsY = (float)(seg.SegY * segSize + _world.Player.Y);
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);

        var levelInfo = digState.DungeonLayout.ResolveLevelInfo(playerAbsZ);
        if (levelInfo is null) return false;
        var depthLevel = levelInfo.Value.Index;
        var currentDungeonIndex = levelInfo.Value.DungeonIndex;

        ctx = new PlayerContext(
            playerAbsX, playerAbsY, playerAbsZ,
            depthLevel, currentDungeonIndex,
            seg.SegX * segSize, seg.SegY * segSize,
            digState.Geometry, digState.Doors, digState);
        return true;
    }

    /// <summary>
    /// Builds a <see cref="PlayerContext"/> for arena mode.
    /// Player coords are direct (no segment offset).
    /// </summary>
    private PlayerContext GetArenaContext() =>
        new PlayerContext(
            (float)_world.Player.X, (float)_world.Player.Y, 0L,
            depthLevel: 0, dungeonIndex: 0,
            segOffsetX: 0, segOffsetY: 0,
            _arenaGeometry, doors: null, digState: null);

    // ── Shared combat methods ───────────────────────────────────────────

    /// <summary>
    /// Starts Core-driven monster melee motion for AI-initiated attacks.
    /// Per-frame resolve runs in <see cref="ProcessMonsterMeleeRunners"/>.
    /// </summary>
    private void ApplyMonsterAttacksToPlayer(
        System.Collections.Generic.IList<MonsterInstance> attackers,
        in PlayerContext ctx)
    {
        if (attackers.Count == 0) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive) return;

        if (_creatureMeleeCombat is null || _monsterService is null)
            return;

        foreach (var attacker in attackers)
        {
            _soundService?.PlayAt(GameSoundId.MonsterSwing, attacker.X, attacker.Y);
            attacker.CurrentAttackId = MonsterAttackPicker.Pick(_monsterSwingRng, MonsterAttackPicker.DefaultEntries);
            attacker.ActiveMeleeAttack = new AttackMotionRunner(
                AttackMotionScripts.Get(attacker.CurrentAttackId),
                Math.Max(1e-4f, attacker.SwingDuration),
                attacker.FacingAngle,
                attacker.X,
                attacker.Y);
        }
    }

    private MonsterMeleeAttackRequest BuildMonsterMeleeAttackRequest(
        MonsterInstance attacker,
        Character player,
        in PlayerContext ctx,
        in AttackMotionTickResult tick)
    {
        var posture = LerpPosture(tick.Phase.PostureStart, tick.Phase.PostureEnd, tick.PhaseLocalT);

        return new MonsterMeleeAttackRequest
        {
            Attacker = attacker,
            AttackerFacingRadians = tick.FacingRadians,
            Player = player,
            DefenderFacingRadians = _sessionController.FacingAngle,
            PlayerAbsX = ctx.PlayerAbsX,
            PlayerAbsY = ctx.PlayerAbsY,
            PlayerAbsZ = ctx.PlayerAbsZ,
            DepthLevel = ctx.DepthLevel,
            PlayerDungeonIndex = ctx.DungeonIndex,
            Geometry = ctx.Geometry,
            Doors = ctx.Doors,
            WeaponReachTiles = 0f,
            SwingShape = tick.SwingShape,
            ShapeGeometry = tick.ShapeGeometry,
            HeightAim = tick.Phase.HeightAim,
            Posture = posture
        };
    }

    private void ProcessMonsterMeleeRunners(in PlayerContext ctx, Func<bool>? onDeathIntercepted = null)
    {
        if (_monsterService is null || _creatureMeleeCombat is null)
            return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive)
            return;

        var dt = Time.DeltaTime;
        foreach (var m in _monsterService.Monsters)
        {
            if (m.ActiveMeleeAttack is null)
                continue;

            var tick = m.ActiveMeleeAttack.Tick(dt);
            m.FacingAngle = tick.FacingRadians;
            m.X = tick.WorldXTiles;
            m.Y = tick.WorldYTiles;
            m.SwingDuration = m.ActiveMeleeAttack.TotalDurationSeconds;
            m.SwingTimer = Math.Max(0f,
                m.ActiveMeleeAttack.TotalDurationSeconds - m.ActiveMeleeAttack.ElapsedSeconds);

            if (tick.ShouldResolveHits)
            {
                var meleeResult = _creatureMeleeCombat.ResolveMonsterVsPlayer(
                    BuildMonsterMeleeAttackRequest(m, character, ctx, tick));
                ApplyMonsterMeleeStrikeFeedback(meleeResult, m, ctx, onDeathIntercepted);
            }

            if (tick.Completed)
                m.ActiveMeleeAttack = null;
        }
    }

    private void ApplyMonsterMeleeStrikeFeedback(
        MonsterMeleeAttackResult meleeResult,
        MonsterInstance attacker,
        in PlayerContext ctx,
        Func<bool>? onDeathIntercepted)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive)
            return;

        var (screenX, screenY) = ctx.WorldToScreen(meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY,
            _tileSize, _cameraPx);

        switch (meleeResult.Kind)
        {
            case MeleeStrikeOutcomeKind.PreRollMiss:
            case MeleeStrikeOutcomeKind.StrikeResolvedNoContact:
                _soundService?.PlayAt(GameSoundId.WeaponMiss, meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY);
                _floatingTextMgr.Spawn("Miss!", new Vector2(screenX, screenY), lifetime: 1.0f);
                break;
            case MeleeStrikeOutcomeKind.LineOfSightBlocked:
                break;
            case MeleeStrikeOutcomeKind.NoTargetInRange:
                break;
            case MeleeStrikeOutcomeKind.LandedNoDamage:
                _soundService?.PlayAt(GameSoundId.WeaponHit, meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY);
                _floatingTextMgr.Spawn("Blocked!", new Vector2(screenX, screenY), lifetime: 1.0f);
                break;
            default:
                _soundService?.PlayAt(GameSoundId.WeaponHit, meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY);
                _soundService?.PlayAt(GameSoundId.PlayerDamage, meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY);
                if (meleeResult.FeedbackDamage > 0)
                    _floatingTextMgr.Spawn($"-{meleeResult.FeedbackDamage:F0}", new Vector2(screenX, screenY), lifetime: 1.2f);
                else if (meleeResult.Kind == MeleeStrikeOutcomeKind.Severed)
                    _floatingTextMgr.Spawn("Severed!", new Vector2(screenX, screenY), lifetime: 1.3f);
                else if (meleeResult.Kind == MeleeStrikeOutcomeKind.Killed)
                    _floatingTextMgr.Spawn("Killed!", new Vector2(screenX, screenY), lifetime: 1.3f);
                break;
        }

        if (MathF.Abs(meleeResult.KnockbackDeltaX) > 0.0001f || MathF.Abs(meleeResult.KnockbackDeltaY) > 0.0001f)
        {
            var newPx = _world.Player.X + meleeResult.KnockbackDeltaX;
            var newPy = _world.Player.Y + meleeResult.KnockbackDeltaY;
            if (_world.IsWalkable(newPx, newPy))
            {
                _world.Player.X = newPx;
                _world.Player.Y = newPy;
            }
        }

        if (meleeResult.SeveredParts is { Count: > 0 } severed)
        {
            var dirX = meleeResult.FeedbackWorldX - attacker.X;
            var dirY = meleeResult.FeedbackWorldY - attacker.Y;
            var dirLen = MathF.Sqrt(dirX * dirX + dirY * dirY);
            if (dirLen > 0.01f) { dirX /= dirLen; dirY /= dirLen; }
            else { dirX = 1f; dirY = 0f; }

            foreach (var limb in severed)
            {
                _severedLimbMgr.Spawn(
                    screenX, screenY,
                    limb.PartType, limb.Mass, limb.DamageDealt,
                    dirX, dirY,
                    meleeResult.FeedbackWorldX, meleeResult.FeedbackWorldY,
                    ctx.DepthLevel, ctx.DungeonIndex,
                    _tileSize,
                    limb.SpeciesId,
                    limb.BloodVolumeLitres,
                    limb.BloodColorPacked);
                _floatingTextMgr.Spawn($"{limb.PartType} severed!",
                    new Vector2(screenX, screenY - 20f), lifetime: 1.5f);
            }
        }

        if ((character.IsDead || character.Health <= 0f) && onDeathIntercepted?.Invoke() == true)
            return;
    }

    /// <summary>
    /// Shared player-attacks-monster logic for both dungeon and arena.
    /// Resolves the hit via Core, plays audio, spawns floating text and severed-limb particles.
    /// </summary>
    private bool TryPlayerAttackMonsterCore(double damage, in PlayerContext ctx)
    {
        if (_monsterService is null || _creatureMeleeCombat is null) return false;

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive) return false;

        var melee = _creatureMeleeCombat.ResolvePlayerVsNearestMonster(BuildPlayerMeleeCombatRequest(character, ctx));
        return ApplyPlayerMeleeResolveFeedback(melee, ctx);
    }

    /// <summary>
    /// Shared player-attacks-corpse logic for both dungeon and arena.
    /// In dungeon mode, destroyed corpses scatter resource chunks onto the floor.
    /// </summary>
    private bool TryPlayerAttackCorpseCore(double damage, in PlayerContext ctx)
    {
        if (_monsterService is null || damage <= 0) return false;

        var result = _monsterService.TryPlayerAttackCorpse(
            ctx.PlayerAbsX, ctx.PlayerAbsY, ctx.DepthLevel, damage);
        if (result is null) return false;

        var (screenX, screenY) = ctx.WorldToScreen(result.Value.WorldX, result.Value.WorldY, _tileSize, _cameraPx);

        var text = result.Value.WasDestroyed ? "Corpse destroyed!" : $"Hit corpse! -{result.Value.Dealt:F0}";
        _floatingTextMgr.Spawn(text, new Vector2(screenX, screenY), lifetime: 1.2f);

        if (result.Value.WasDestroyed && ctx.DigState is not null)
        {
            var corpse = result.Value.Corpse;
            var rng = new System.Random();
            var chunkCount = corpse.ResourceChunks.Count;

            foreach (var chunk in corpse.ResourceChunks.Values)
            {
                var angle = rng.NextDouble() * System.Math.PI * 2.0;
                var dist = 0.3 + rng.NextDouble() * 1.2;
                chunk.X = result.Value.WorldX + (float)(System.Math.Cos(angle) * dist);
                chunk.Y = result.Value.WorldY + (float)(System.Math.Sin(angle) * dist);
                chunk.Z = ctx.PlayerAbsZ;
                chunk.IsActive = true;
                ctx.DigState.ResourceChunks.Add(chunk);
            }

            if (chunkCount > 0)
            {
                _floatingTextMgr.Spawn($"+{chunkCount} resources dropped!",
                    new Vector2(screenX, screenY - _tileSize * 0.5f), lifetime: 1.5f);
            }

            corpse.ClearResourceChunks();
        }

        return true;
    }

    // -- Grip / Animation Integration ---------------------------------------

    /// <summary>
    /// Recomputes the player's weapon grip from current held weapon and creature stats,
    /// then pushes the result to the articulated renderer. Call whenever the equipped
    /// weapon changes (equip, unequip, pickup, weapon break).
    /// </summary>
    private void RecalculatePlayerGrip()
    {
        if (_playerLimbRenderer is null)
            return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _playerLimbRenderer.UpdateGrip(null);
            return;
        }

        var weaponId = character.MainHandItemId;
        if (weaponId is null)
        {
            _playerLimbRenderer.UpdateGrip(null);
            return;
        }

        var weapon = _characterService.GetItem(weaponId.Value);
        var grip = _gripAssessmentService.Assess(character, weapon);
        _playerLimbRenderer.UpdateGrip(grip);
    }

    /// <summary>
    /// Handles animation events fired by the player's articulated animation controller.
    /// Routes events to gameplay systems (sound, combat timing, visual feedback).
    /// </summary>
    private void HandlePlayerAnimationEvent(AnimationEvent evt)
    {
        switch (evt.EventId)
        {
            case AnimationEventId.SwingStart:
                _soundService?.Play(GameSoundId.PlayerSwing);
                break;

            case AnimationEventId.Impact:
                _soundService?.Play(GameSoundId.WeaponHit);
                break;

            case AnimationEventId.SwingEnd:
                break;

            case AnimationEventId.Footstep:
                _soundService?.Play(GameSoundId.PlayerFootstep);
                break;
        }
    }

    /// <summary>
    /// Handles animation events fired by per-monster articulated animation controllers.
    /// Routes impact events to sound effects; future expansion can synchronise
    /// monster damage timing with the animated impact point.
    /// </summary>
    private void HandleMonsterAnimationEvent(EntityId monsterId, AnimationEvent evt)
    {
        switch (evt.EventId)
        {
            case AnimationEventId.Impact:
                var monster = _monsterService?.Monsters.FirstOrDefault(m => m.Id == monsterId);
                if (monster is not null)
                    _soundService?.PlayAt(GameSoundId.MonsterSwing, monster.X, monster.Y);
                break;

            case AnimationEventId.Footstep:
                var footstepMonster = _monsterService?.Monsters.FirstOrDefault(m => m.Id == monsterId);
                if (footstepMonster is not null)
                    _soundService?.PlayAt(GameSoundId.MonsterFootstep, footstepMonster.X, footstepMonster.Y);
                break;
        }
    }
}

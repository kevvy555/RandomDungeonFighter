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

}

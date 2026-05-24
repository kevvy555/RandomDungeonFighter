using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Arena;
using Nez;
using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Facade;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services.GameInput;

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


public sealed partial class DungeonGameScene : BaseScene
{
    private readonly Action _backToDungeonGen;
    private readonly Action? _onOpenCrafting;
    private readonly Action? _onOpenSaveGame;
    private readonly MultiplayerManager _multiplayer;
    private readonly CharacterService _characterService;
    private readonly IRunEndPolicyResolver _runEndPolicyResolver = new RunEndPolicyResolver();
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

    // ── Monster system ──
    private MonsterService? _monsterService;
    private MonsterRenderer? _monsterRenderer;
    private readonly GripAssessmentService _gripAssessmentService = new();

    // ── Combat pipeline services ──
    private DungeonCombatPipeline? _combatPipeline;
    private CreatureMeleeCombatService? _creatureMeleeCombat;

    /// <summary>Camera used only for screen-pixel creature bleed particle rendering in the dungeon pass.</summary>
    private Camera? _creatureBleedScreenCamera;

    private readonly GameSessionController _sessionController;
    private SegmentWorld _world;
    private readonly IRunEndPolicy _runEndPolicy;

    private Texture2D? _doorTex;
    private Texture2D? _doorOpenTex;
    private Texture2D? _playerTex; // legacy fallback for remote players
    private Rendering.CharacterBodyRenderer? _bodyRenderer;
    private Rendering.CreatureLimbRenderer? _playerLimbRenderer;
    private Effect? _ellipseClipEffect;

    private ContourRenderer? _contour;

    // -- Render toggles --
    private readonly ComponentRenderState _renderState = new();
    private DungeonTileTextureManager? _dungeonTextures;

    /// <summary>Master visual scale for creature sprites (limbs, monsters); not used for collision.</summary>
    private float _creatureSpriteScale = 1f;

    /// <summary>Player collision radius in tile units, independent of <see cref="_creatureSpriteScale"/>.</summary>
    private const float PlayerCollisionRadiusTiles = 0.1f;

    private int _prevScrollValue;
    private MouseState _prevMouse;

    private const int HudRenderLayer = 999;
    private const int ParticleRenderLayer = 998;
    private const float DebugCameraSpeed = 15f;

    /// <summary>Owns all HUD UI elements, state, and update logic. Initialised in OnStart.</summary>
    private DungeonHudController _hud = null!;

    private bool _contentLoaded;

    // ── Render coordinator ──
    /// <summary>Camera, render path selection, tile/player/monster/effects draw ordering. Initialised in OnStart.</summary>
    private DungeonRenderCoordinator _rendering = null!;

    // ── Interaction controller ──
    /// <summary>Routes world mouse clicks (doors, mining, pickups, surface entry). Initialised in OnStart.</summary>
    private DungeonInteractionController _interaction = null!;

    // ── Combat presentation controller ──
    /// <summary>Combat audio, floating text, severed-limb particles, and knockback feedback. Initialised in OnStart.</summary>
    private DungeonCombatPresentationController _combatPresentation = null!;

    // ── Monster controller ──
    /// <summary>Monster spawning, AI update, swing timers, and footstep sounds. Initialised in OnStart.</summary>
    private DungeonMonsterController _monsters = null!;

    // ── Creature condition effects controller ──
    /// <summary>Player bleeding, limb blood drain, creature wound drips, hit bursts, and blood pools. Initialised in OnStart.</summary>
    private CreatureConditionEffectsController _effects = null!;

    // ── Input controller ──
    /// <summary>Per-frame keyboard/mouse-wheel input: debug toggles, render toggles, limb inspector, inventory keys, camera zoom, movement. Initialised in OnStart.</summary>
    private DungeonInputController _inputController = null!;

    // ── Melee combat controller ──
    /// <summary>Attack motion, hit resolution, context resolution, monster melee runners, debug overlay, animation events. Initialised in OnStart.</summary>
    private DungeonMeleeCombatController _combatController = null!;

    // ── Inventory controller ──
    /// <summary>Inventory and equipment operations: drop, equip, unequip, worn-item queries. Initialised in OnStart.</summary>
    private DungeonInventoryController _inventoryController = null!;

    // ── Mining / swing handler ──
    private MiningSwingHandler? _miningHandler;
    private DoorInteractionHandler? _doorHandler;
    private ItemPickupHandler? _pickupHandler;
    private readonly DungeonDropRuntime _drops = new();
    private DungeonWorldDropProvider? _worldDropProvider;
    private readonly DungeonPlayerAttackState _attack = new();
    private Rendering.DungeonTileRenderer? _tileRenderer;
    /// <summary>Base seconds between free-roam melee attempts at injury attack speed 1.0; injury slows by lengthening recovery.</summary>
    private const float PlayerMeleeBaseRecoverySeconds = 0.35f;

    // -- Grip change detection --
    private EntityId? _lastKnownWeaponId;

    // ?? Footstep tracking ??
    private float _playerFootstepAccum;
    private const float FootstepDistanceThreshold = 0.55f;
    private readonly FloatingTextManager _floatingTextMgr = new();
    private readonly SeveredLimbManager _severedLimbMgr = new();

    // ── Severed limb blood drain ─────────────────────────────────────────
    private SpaceRenderer? _spaceRenderer;
    private DebugOverlayRenderer? _debugOverlay;

    // ── Dungeon objective tracking ──
    private int _activeDungeonIndex = -1;
    /// <summary>All dungeon indices the player has entered this session, in order of first entry.</summary>
    private readonly List<int> _enteredDungeonIndices = new();

    /// <summary>
    /// Returns the appropriate SamplerState for world tile rendering.
    /// LinearClamp produces smooth filtering for high-res textures downscaled to tile size;
    /// PointClamp is used for the debug colour view where sharp pixel edges are desired.
    /// </summary>
    private SamplerState TileSamplerState => _renderState.Environment == ComponentRenderMode.FullGraphics ? SamplerState.LinearClamp : SamplerState.PointClamp;

    public DungeonGameScene(CharacterService characterService, MultiplayerManager multiplayer, Action backToDungeonGen, IDefinitionStore? definitionStore = null, IDerivedStatsService? derivedStatsService = null, Action? onOpenCrafting = null, Action? onOpenSaveGame = null, GameSettings? audioSettings = null, GameTimeService? gameTimeService = null, ArenaConfig? arenaConfig = null, Action? onReturnToArenaSetup = null)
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

        // Monster system and combat pipeline
        if (definitionStore is not null)
        {
            _combatPipeline = new DungeonCombatPipeline(
                definitionStore,
                _characterService.ItemStorage,
                audioSettings,
                gameTimeService);
            combatOutcomeProcessor = _combatPipeline.CombatOutcomeProcessor;

            // Build an attack builder so monsters use their actual weapon type (not hardcoded Blunt).
            // Requires DerivedStatsService — gracefully degrades to null (Blunt fallback) if unavailable.
            var attackBuilder = _derivedStatsService is not null
                ? new CombatAttackBuilder(new CombatContactPartSelector(), _derivedStatsService)
                : null;

            _monsterService = new MonsterService(
                _combatPipeline.SpeciesStore, definitionStore, Environment.TickCount,
                _characterService.ItemStorage, _combatPipeline.EquipService,
                maxMonstersPerRoom: GameSessionStore.Current?.Config.MaxMonstersPerRoom ?? 20,
                maxMonstersPerCorridor: GameSessionStore.Current?.Config.MaxMonstersPerCorridor ?? 5,
                baseBudget: GameSessionStore.Current?.Config.MonsterBaseBudget ?? MonsterBudget.BaseBudget,
                maxPerLevelOverride: GameSessionStore.Current?.Config.MonsterMaxPerLevel ?? 0,
                attackBuilder: attackBuilder,
                injuryEffectService: _combatPipeline.InjuryEffectService,
                injuryDefService: _combatPipeline.InjuryEffectDefinitionService);
            _creatureMeleeCombat = new CreatureMeleeCombatService(
                _combatPipeline.CombatService, _monsterService, _combatPipeline.SpeciesStore);
            _monsterRenderer = new MonsterRenderer();
        }

        var session = GameSessionStore.Current
                   ?? throw new InvalidOperationException("No active dungeon session. Please start from the lobby.");
        _runEndPolicy = _runEndPolicyResolver.Resolve(session.RunMode);
        IsArenaMode = session.RunMode == GameRunMode.Arena;
        _arenaConfig = arenaConfig;
        _onReturnToArenaSetup = onReturnToArenaSetup;

        // Register dungeon scenarios with the monster service for boss death detection
        if (_monsterService is not null && session.DungeonScenarios.Count > 0)
        {
            _monsterService.RegisterScenarios(session.DungeonScenarios.Values);
            _monsterService.DungeonObjectiveCompleted += scenario => _hud?.OnDungeonObjectiveCompleted(scenario);
        }

        _sessionController = new GameSessionController(session, _multiplayer, _characterService,
            _combatPipeline?.InjuryEffectService, _combatPipeline?.InjuryEffectDefinitionService);

        // Wire weapon collision: lets the session controller build per-part OBBs each frame
        // for collision checks and the debug overlay.
        if (_definitionStore is not null)
        {
            _sessionController.WeaponCollisionDefs = _definitionStore;
            _sessionController.PlayerWeaponGetter = () =>
            {
                var character = _characterService.GetCurrentCharacter();
                var weaponId = character?.MainHandItemId;
                return weaponId.HasValue ? _characterService.ItemStorage.GetItem(weaponId.Value) : null;
            };
        }

        // Restore mode/position state from a previous scene transition (save, crafting, etc.)
        var restoredController = false;
        if (session.LastControllerSnapshot is { } snapshot)
        {
            _sessionController.RestoreSnapshot(snapshot);
            session.LastControllerSnapshot = null;
            restoredController = true;
        }

        var resumedFromSave = session.ResumedFromSave;
        if (restoredController || resumedFromSave)
            _sessionController.ResumeFromPersistedState();

        session.ResumedFromSave = false;

        RegisterPreSaveCapture(session);

        _world = _sessionController.World;

        if (resumedFromSave)
            BootstrapWorldEntitiesFromSave();

        _worldDropProvider = new DungeonWorldDropProvider(
            _sessionController,
            _drops,
            _monsterService,
            combatOutcomeProcessor);
        _worldDropProvider.GetOrCreate();

        if (combatOutcomeProcessor is not null)
        {
            combatOutcomeProcessor.ResolveDropContext = target =>
            {
                var location = _worldDropProvider!.ResolveDropLocationContext();
                var segSize = _sessionController.Session.Config.SegmentSizeTiles;
                var playerAbsZ = (long)Math.Round(_sessionController.ZSlice * segSize);
                if (target is MonsterInstance monster)
                {
                    return new DropActorContext(
                        monster.X,
                        monster.Y,
                        monster.DepthLevel,
                        monster.DungeonIndex,
                        string.IsNullOrWhiteSpace(target.SpeciesId) ? "generic" : target.SpeciesId,
                        location,
                        playerAbsZ);
                }

                var playerSeg = _sessionController.World.Player.Position.Segment;
                var absX = (float)(playerSeg.SegX * segSize + _sessionController.World.Player.X);
                var absY = (float)(playerSeg.SegY * segSize + _sessionController.World.Player.Y);
                var depth = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelIndex(playerAbsZ) ?? 0;
                var dungeonIndex = _sessionController.CurrentDigState?.DungeonLayout?.ResolveLevelInfo(playerAbsZ)?.DungeonIndex ?? 0;
                return new DropActorContext(
                    absX,
                    absY,
                    depth,
                    dungeonIndex,
                    string.IsNullOrWhiteSpace(target.SpeciesId) ? "generic" : target.SpeciesId,
                    location,
                    playerAbsZ);
            };
        }

        SyncPlayerCollisionFromCharacter();

        SubscribeSpatialEvents();
    }


    private void RegisterPreSaveCapture(GameSession session)
    {
        _ = session;
        GameSessionStore.PreSaveCapture = _ => FlushWorldRuntimeToDigState();
    }

    /// <summary>
    /// Copies live dungeon world state into the session dig state for persistence.
    /// Used when opening the menu, before save, and when the dungeon scene unloads.
    /// </summary>
    private void FlushWorldRuntimeToDigState()
    {
        _sessionController.SaveSnapshot();
        var digState = _sessionController.CurrentDigState;
        if (_monsterService is not null && digState is not null)
            _monsterService.PersistToDigState(digState);
    }

    /// <summary>
    /// Hydrates live monster/corpse lists from persisted dig state before the first monster update tick.
    /// </summary>
    private void BootstrapWorldEntitiesFromSave()
    {
        if (_monsterService is null)
            return;

        _monsterService.ResetWorldEntityRestoreState();
        var digState = _sessionController.CurrentDigState;
        if (digState is not null)
            _monsterService.RestoreFromDigState(digState);
    }

    // ── Shared combat context ───────────────────────────────────────────

    /// <summary>
    /// Resolved player position and dungeon-specific state used by shared combat methods.
    /// Populated differently for dungeon vs arena so all shared logic below stays identical.
    /// </summary>

}


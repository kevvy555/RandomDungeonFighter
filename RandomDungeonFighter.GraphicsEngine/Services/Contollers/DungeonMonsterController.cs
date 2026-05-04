using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Delegate for the per-frame player bleed tick, called from within monster update.
/// </summary>
internal delegate bool TickPlayerBleedCallback(
    float deltaTime, float playerAbsX, float playerAbsY, int depthLevel, int currentDungeonIndex);

/// <summary>
/// Owns monster spawning, AI update, swing timers, footstep sounds, and arena-geometry lazy init.
/// Delegates combat feedback, bleed, and rendering to callbacks supplied by the scene.
/// </summary>
internal sealed class DungeonMonsterController
{
    // ── Constants ─────────────────────────────────────────────────────────

    /// <summary>Monster footstep sound plays when a monster has moved this far since the last step.</summary>
    internal const float FootstepDistanceThreshold = 0.55f;

    // ── Owned state ───────────────────────────────────────────────────────

    private bool _spawnedForLevel;
    private int _lastDepthLevel = -1;
    private int _lastDungeonIndex = -1;

    /// <summary>Arena floor geometry created lazily on the first arena monster update.</summary>
    internal VoxelGeometryState? ArenaGeometry { get; private set; }

    // ── Direct service references ─────────────────────────────────────────

    private readonly MonsterService? _monsterService;
    private readonly GameSessionController _sessionController;
    private readonly CharacterService _characterService;
    private readonly IDefinitionStore? _definitionStore;
    private readonly SoundService? _soundService;
    private readonly SegmentWorld _world;

    // ── Dungeon-activation state (shared with scene) ──────────────────────

    private readonly Func<int> _getActiveDungeonIndex;

    /// <summary>
    /// Called when the player enters a new dungeon section.
    /// Receives the new dungeon index and the active scenario (may be null).
    /// Scene is responsible for updating <c>_activeDungeonIndex</c> and <c>_enteredDungeonIndices</c>.
    /// </summary>
    private readonly Action<int, DungeonScenario?> _onDungeonActivating;

    // ── Cross-cutting callbacks ───────────────────────────────────────────

    private readonly Action<IList<MonsterInstance>, PlayerContext> _applyMonsterAttacks;
    private readonly Action<PlayerContext, Func<bool>?> _processMonsterMeleeRunners;
    private readonly TickPlayerBleedCallback _tickPlayerBleed;
    private readonly Action<MonsterInstance> _ensureMonsterSpriteLoaded;
    private readonly Action<float> _updateMonsterRenderer;
    private readonly Func<bool> _isArenaMode;
    private readonly Func<ArenaConfig?> _getArenaConfig;
    private readonly Func<bool> _arenaInterceptDeath;

    internal DungeonMonsterController(
        MonsterService? monsterService,
        GameSessionController sessionController,
        CharacterService characterService,
        IDefinitionStore? definitionStore,
        SoundService? soundService,
        SegmentWorld world,
        Func<int> getActiveDungeonIndex,
        Action<int, DungeonScenario?> onDungeonActivating,
        Action<IList<MonsterInstance>, PlayerContext> applyMonsterAttacks,
        Action<PlayerContext, Func<bool>?> processMonsterMeleeRunners,
        TickPlayerBleedCallback tickPlayerBleed,
        Action<MonsterInstance> ensureMonsterSpriteLoaded,
        Action<float> updateMonsterRenderer,
        Func<bool> isArenaMode,
        Func<ArenaConfig?> getArenaConfig,
        Func<bool> arenaInterceptDeath)
    {
        _monsterService = monsterService;
        _sessionController = sessionController;
        _characterService = characterService;
        _definitionStore = definitionStore;
        _soundService = soundService;
        _world = world;
        _getActiveDungeonIndex = getActiveDungeonIndex;
        _onDungeonActivating = onDungeonActivating;
        _applyMonsterAttacks = applyMonsterAttacks;
        _processMonsterMeleeRunners = processMonsterMeleeRunners;
        _tickPlayerBleed = tickPlayerBleed;
        _ensureMonsterSpriteLoaded = ensureMonsterSpriteLoaded;
        _updateMonsterRenderer = updateMonsterRenderer;
        _isArenaMode = isArenaMode;
        _getArenaConfig = getArenaConfig;
        _arenaInterceptDeath = arenaInterceptDeath;
    }

    // ── Per-frame update ─────────────────────────────────────────────────

    /// <summary>
    /// Ticks the monster subsystem for the current frame.
    /// Routes to arena or dungeon mode internally.
    /// </summary>
    internal void Update(float deltaTime)
    {
        if (_monsterService is null) return;

        if (_isArenaMode())
        {
            UpdateArena(deltaTime);
            return;
        }

        UpdateDungeon(deltaTime);
    }

    // ── Private: dungeon update ──────────────────────────────────────────

    private void UpdateDungeon(float deltaTime)
    {
        var digState = _sessionController.CurrentDigState;
        if (digState is null) return;

        var layout = digState.DungeonLayout;
        if (layout is null) return;

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = seg.SegX * segSize + _world.Player.X;
        var playerAbsY = seg.SegY * segSize + _world.Player.Y;
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);

        var levelInfo = layout.ResolveLevelInfo(playerAbsZ);
        if (levelInfo is null) return;
        var depthLevel = levelInfo.Value.Index;
        var currentDungeonIndex = levelInfo.Value.DungeonIndex;

        // Notify scene when the player enters a new dungeon section
        var session = _sessionController.Session;
        DungeonScenario? activeScenario = null;
        if (currentDungeonIndex >= 0
            && session.DungeonScenarios.TryGetValue(currentDungeonIndex, out activeScenario))
        {
            if (_getActiveDungeonIndex() != currentDungeonIndex)
                _onDungeonActivating(currentDungeonIndex, activeScenario);
        }

        // Wire entity collision callback for player–monster, player–corpse, player–door-panel
        var playerStrength = _characterService.GetCurrentCharacter()?.Strength ?? 10.0;
        var segOffsetX = (float)(seg.SegX * segSize);
        var segOffsetY = (float)(seg.SegY * segSize);
        var doorInstances = digState.Doors.AllDoors;
        _world.EntityCollisionCallback = _monsterService!.CreatePlayerCollisionResolver(
            playerStrength, depthLevel, segOffsetX, segOffsetY,
            doorInstances, playerAbsZ,
            getPlayerTileHalfExtents: () => TorsoCollisionBounds.GetHalfExtentsOrFallback(_world.Player),
            getPlayerAngleRad: () => _sessionController.FacingAngle,
            playerDungeonIndex: currentDungeonIndex);

        // Spawn monsters for this depth level if needed
        if (!_spawnedForLevel || depthLevel != _lastDepthLevel || currentDungeonIndex != _lastDungeonIndex)
        {
            _spawnedForLevel = true;
            _lastDepthLevel = depthLevel;
            _lastDungeonIndex = currentDungeonIndex;

            if (!_monsterService.RestoreFromDigState(digState))
            {
                int? excludeRoomId = null;
                if (activeScenario is not null)
                {
                    foreach (var kvp in activeScenario.RoomRoles)
                    {
                        if (kvp.Value == RoomType.Boss)
                        {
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

                if (_definitionStore is not null)
                    _monsterService.SpawnKeysForLevel(digState, layout, depthLevel, _characterService.ItemStorage);
            }

            // Spawn boss if this level contains the boss room for the active scenario
            if (activeScenario is not null && !activeScenario.BossSpawned && !activeScenario.IsCompleted)
            {
                foreach (var kvp in activeScenario.RoomRoles)
                {
                    if (kvp.Value != RoomType.Boss) continue;
                    SphereDungeonLayout.RoomInfo? bossRoom = null;
                    foreach (var room in layout.Rooms)
                    {
                        if (room.Id == kvp.Key && room.LevelIndex == depthLevel)
                        {
                            bossRoom = room;
                            break;
                        }
                    }
                    if (bossRoom is not null)
                    {
                        var boss = _monsterService.SpawnBossForScenario(activeScenario, bossRoom.Value, depthLevel);
                        _ensureMonsterSpriteLoaded(boss);
                    }
                    break;
                }
            }

            foreach (var m in _monsterService.Monsters)
                _ensureMonsterSpriteLoaded(m);
        }

        var playerDex = _characterService.GetCurrentCharacter()?.Dexterity ?? 10.0;
        var (playerHw, playerHd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(_world.Player);
        var attackers = _monsterService.Update(
            (float)playerAbsX, (float)playerAbsY, depthLevel,
            deltaTime, digState.Geometry, playerAbsZ,
            playerHw, playerHd, _sessionController.FacingAngle,
            playerStrength: playerStrength, playerDexterity: playerDex,
            doors: digState.Doors, digState: digState,
            playerDungeonIndex: currentDungeonIndex);

        var dungeonCtx = new PlayerContext(
            (float)playerAbsX, (float)playerAbsY, playerAbsZ,
            depthLevel, currentDungeonIndex,
            seg.SegX * segSize, seg.SegY * segSize,
            digState.Geometry, digState.Doors, digState);

        _applyMonsterAttacks(attackers, dungeonCtx);
        _processMonsterMeleeRunners(dungeonCtx, null);

        if (_tickPlayerBleed(deltaTime, (float)playerAbsX, (float)playerAbsY, depthLevel, currentDungeonIndex))
            return;

        _updateMonsterRenderer(deltaTime);

        TickSwingTimers(deltaTime);
        TickFootstepSounds(depthLevel, currentDungeonIndex);
    }

    // ── Private: arena update ─────────────────────────────────────────────

    private void UpdateArena(float deltaTime)
    {
        var arenaConfig = _getArenaConfig();
        if (arenaConfig is null) return;

        // Lazily build arena floor geometry
        if (ArenaGeometry is null)
        {
            ArenaGeometry = new VoxelGeometryState();
            var size = arenaConfig.RoomSize;
            for (int y = 1; y < size - 1; y++)
            for (int x = 1; x < size - 1; x++)
                ArenaGeometry.SetDug(x, y, 0);
        }

        var playerAbsX = _world.Player.X;
        var playerAbsY = _world.Player.Y;
        const int depthLevel = 0;
        const long absZ = 0;

        // Ensure monster sprites are loaded
        foreach (var m in _monsterService!.Monsters)
            _ensureMonsterSpriteLoaded(m);

        var playerStrength = _characterService.GetCurrentCharacter()?.Strength ?? 10.0;
        _world.EntityCollisionCallback = _monsterService.CreatePlayerCollisionResolver(
            playerStrength, depthLevel, 0f, 0f,
            getPlayerTileHalfExtents: () => TorsoCollisionBounds.GetHalfExtentsOrFallback(_world.Player),
            getPlayerAngleRad: () => _sessionController.FacingAngle,
            playerDungeonIndex: 0);

        var playerDex = _characterService.GetCurrentCharacter()?.Dexterity ?? 10.0;
        var (playerHw, playerHd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(_world.Player);
        var attackers = _monsterService.Update(
            (float)playerAbsX, (float)playerAbsY, depthLevel,
            deltaTime, ArenaGeometry, absZ,
            playerHw, playerHd, _sessionController.FacingAngle,
            playerStrength: playerStrength, playerDexterity: playerDex);

        var arenaCtx = new PlayerContext(
            (float)playerAbsX, (float)playerAbsY, 0,
            0, 0, 0, 0, ArenaGeometry, doors: null, digState: null);

        _applyMonsterAttacks(attackers, arenaCtx);
        _processMonsterMeleeRunners(arenaCtx, () => _arenaInterceptDeath());

        if (_tickPlayerBleed(deltaTime, (float)playerAbsX, (float)playerAbsY, depthLevel, currentDungeonIndex: 0))
            return;

        _updateMonsterRenderer(deltaTime);
        TickSwingTimers(deltaTime);
    }

    // ── Private helpers ──────────────────────────────────────────────────

    private void TickSwingTimers(float deltaTime)
    {
        foreach (var m in _monsterService!.Monsters)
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
    }

    private void TickFootstepSounds(int depthLevel, int dungeonIndex)
    {
        if (_soundService is null) return;

        foreach (var m in _monsterService!.Monsters)
        {
            if (m.State != MonsterState.Alive) continue;
            if (m.DepthLevel != depthLevel || m.DungeonIndex != dungeonIndex) continue;

            if (m.FootstepAccum >= FootstepDistanceThreshold)
            {
                m.FootstepAccum -= FootstepDistanceThreshold;
                _soundService.PlayAt(GameSoundId.MonsterFootstep, m.X, m.Y);
            }
        }
    }
}

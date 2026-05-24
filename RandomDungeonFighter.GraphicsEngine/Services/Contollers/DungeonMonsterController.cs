using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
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

    // ── Direct service references ─────────────────────────────────────────

    private readonly MonsterService? _monsterService;
    private readonly GameSessionController _sessionController;
    private readonly CharacterService _characterService;
    private readonly IDefinitionStore? _definitionStore;
    private readonly SoundService? _soundService;
    private readonly Func<SegmentWorld> _getWorld;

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
    private readonly Func<bool> _arenaInterceptDeath;

    internal DungeonMonsterController(
        MonsterService? monsterService,
        GameSessionController sessionController,
        CharacterService characterService,
        IDefinitionStore? definitionStore,
        SoundService? soundService,
        Func<SegmentWorld> getWorld,
        Func<int> getActiveDungeonIndex,
        Action<int, DungeonScenario?> onDungeonActivating,
        Action<IList<MonsterInstance>, PlayerContext> applyMonsterAttacks,
        Action<PlayerContext, Func<bool>?> processMonsterMeleeRunners,
        TickPlayerBleedCallback tickPlayerBleed,
        Action<MonsterInstance> ensureMonsterSpriteLoaded,
        Action<float> updateMonsterRenderer,
        Func<bool> isArenaMode,
        Func<bool> arenaInterceptDeath)
    {
        _monsterService = monsterService;
        _sessionController = sessionController;
        _characterService = characterService;
        _definitionStore = definitionStore;
        _soundService = soundService;
        _getWorld = getWorld;
        _getActiveDungeonIndex = getActiveDungeonIndex;
        _onDungeonActivating = onDungeonActivating;
        _applyMonsterAttacks = applyMonsterAttacks;
        _processMonsterMeleeRunners = processMonsterMeleeRunners;
        _tickPlayerBleed = tickPlayerBleed;
        _ensureMonsterSpriteLoaded = ensureMonsterSpriteLoaded;
        _updateMonsterRenderer = updateMonsterRenderer;
        _isArenaMode = isArenaMode;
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
        UpdateDungeon(deltaTime);
    }

    // ── Private: dungeon update ──────────────────────────────────────────

    private void UpdateDungeon(float deltaTime)
    {
        var world = _getWorld();
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = seg.SegX * segSize + world.Player.X;
        var playerAbsY = seg.SegY * segSize + world.Player.Y;
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);

        // Always keep player collision resolver wired, even if dungeon layout isn't ready.
        // Arena flows can run with partial/no dig-state, but still need player<->monster push.
        var playerStrength = _characterService.GetCurrentCharacter()?.Strength ?? 10.0;
        var segOffsetX = (float)(seg.SegX * segSize);
        var segOffsetY = (float)(seg.SegY * segSize);
        var fallbackDepthLevel = 0;
        var fallbackDungeonIndex = 0;
        var fallbackDoors = _sessionController.CurrentDigState?.Doors.AllDoors;
        world.EntityCollisionCallback = _monsterService!.CreatePlayerCollisionResolver(
            playerStrength, fallbackDepthLevel, segOffsetX, segOffsetY,
            fallbackDoors, playerAbsZ,
            getPlayerTileHalfExtents: () => TorsoCollisionBounds.GetHalfExtentsOrFallback(world.Player),
            getPlayerAngleRad: () => _sessionController.FacingAngle,
            playerDungeonIndex: fallbackDungeonIndex);

        var digState = _sessionController.CurrentDigState;
        if (digState is null) return;

        var layout = digState.DungeonLayout;
        if (layout is null) return;

        var levelInfo = layout.ResolveLevelInfo(playerAbsZ);
        if (levelInfo is null) return;
        var depthLevel = levelInfo.Value.Index;
        var currentDungeonIndex = levelInfo.Value.DungeonIndex;

        // Notify scene when the player enters a new dungeon section
        var session = _sessionController.Session;
        DungeonScenario? activeScenario = null;
        var bodyRegionId = _sessionController.GetCurrentCelestialBodyRegionId();
        if (bodyRegionId.HasValue
            && currentDungeonIndex >= 0
            && session.TryGetDungeonScenario(bodyRegionId.Value, currentDungeonIndex, out activeScenario))
        {
            if (_getActiveDungeonIndex() != currentDungeonIndex)
                _onDungeonActivating(currentDungeonIndex, activeScenario);
        }

        // Wire entity collision callback for player–monster, player–corpse, player–door-panel
        var doorInstances = digState.Doors.AllDoors;
        world.EntityCollisionCallback = _monsterService!.CreatePlayerCollisionResolver(
            playerStrength, depthLevel, segOffsetX, segOffsetY,
            doorInstances, playerAbsZ,
            getPlayerTileHalfExtents: () => TorsoCollisionBounds.GetHalfExtentsOrFallback(world.Player),
            getPlayerAngleRad: () => _sessionController.FacingAngle,
            playerDungeonIndex: currentDungeonIndex);

        // Spawn monsters for this depth level if needed
        if (!_spawnedForLevel || depthLevel != _lastDepthLevel || currentDungeonIndex != _lastDungeonIndex)
        {
            _spawnedForLevel = true;
            _lastDepthLevel = depthLevel;
            _lastDungeonIndex = currentDungeonIndex;

            var restoredFromSave = _monsterService.RestoreFromDigState(digState);
            var hasWorldEntities = restoredFromSave
                || _monsterService.Monsters.Count > 0
                || _monsterService.DeadMonsters.Count > 0;

            if (!hasWorldEntities)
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
        var (playerHw, playerHd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(world.Player);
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
        _processMonsterMeleeRunners(dungeonCtx, () => _arenaInterceptDeath());

        if (_tickPlayerBleed(deltaTime, (float)playerAbsX, (float)playerAbsY, depthLevel, currentDungeonIndex))
            return;

        _updateMonsterRenderer(deltaTime);

        TickSwingTimers(deltaTime);
        TickFootstepSounds(depthLevel, currentDungeonIndex);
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

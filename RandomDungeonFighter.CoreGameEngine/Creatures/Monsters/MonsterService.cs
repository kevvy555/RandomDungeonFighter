using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

/// <summary>
/// Top-level orchestrator for the monster system. Manages the active monster list,
/// corpse list, spawning, per-tick AI updates, simulation tier assignment,
/// death → corpse transitions, and corpse aging/cleanup.
/// </summary>
public sealed class MonsterService
{
    // ── Simulation tier distance thresholds (in tiles) ──────────────
    private const float FullTierRange = 50f;
    private const float ReducedTierRange = 80f;

    private readonly List<MonsterInstance> _monsters = [];
    private readonly List<MonsterInstance> _deadMonsters = [];
    private readonly MonsterSpawner _spawner;
    private readonly IDefinitionStore _defs;
    private readonly ItemStorageService? _itemStorage;
    private readonly Random _rng;
    private readonly SpeciesDefinitionStore _speciesStore;
    private readonly BleedService _bleedService = new();
    private readonly CombatAttackBuilder? _attackBuilder;
    private readonly InjuryEffectService? _injuryEffectService;
    private readonly IInjuryEffectDefinitionService? _injuryDefService;

    // Per-monster AI timers (indexed by position in _monsters list — rebuilt on spawn)
    private readonly List<float> _repathTimers = [];
    private readonly List<float> _wanderTimers = [];

    /// <summary>10Hz AI decision throttle accumulator (spec 2.19.3).</summary>
    private float _aiAccumulator;

    /// <summary>AI decision update interval in seconds (spec 2.19.3: 10 times per second).</summary>
    private const float AiUpdateInterval = 0.1f;

    /// <summary>Corpse stack heights per tile (spec 2.17: max 3 high). Key: (tileX, tileY, depthLevel).</summary>
    private readonly Dictionary<(int, int, int), int> _corpseStackGrid = new();

    /// <summary>One-shot blood burst requests from combat hits, consumed each frame by the renderer.</summary>
    private readonly List<HitBloodBurstRequest> _hitBurstRequests = [];

    /// <summary>Per-frame bleed snapshots for all actively bleeding creatures.</summary>
    private readonly List<CreatureBleedSnapshot> _bleedSnapshots = [];

    /// <summary>
    /// Per-monster tile-space offsets from monster world centre to weapon-hand grip.
    /// Populated each frame by the graphics engine from cached limb-renderer part anchors.
    /// Used when building per-monster weapon OBBs for wall collision so the geometry tracks
    /// the visually rendered weapon position rather than the monster's exact world centre.
    /// </summary>
    private readonly Dictionary<EntityId, (float X, float Y)> _monsterHandTileOffsets = [];

    /// <summary>Fired when a boss kill completes a dungeon objective.</summary>
    public event Action<DungeonScenario>? DungeonObjectiveCompleted;

    /// <summary>Active dungeon scenarios for boss death detection.</summary>
    private readonly List<DungeonScenario> _activeScenarios = [];

    /// <summary>Boss names already used in this session (for uniqueness).</summary>
    private readonly HashSet<string> _usedBossNames = new();

    public MonsterService(SpeciesDefinitionStore speciesStore, IDefinitionStore defs, int seed,
        ItemStorageService? itemStorage = null, EquipService? equipService = null,
        int maxMonstersPerRoom = 10, int maxMonstersPerCorridor = 3,
        int baseBudget = MonsterBudget.BaseBudget, int maxPerLevelOverride = 0,
        CombatAttackBuilder? attackBuilder = null,
        InjuryEffectService? injuryEffectService = null,
        IInjuryEffectDefinitionService? injuryDefService = null)
    {
        _defs = defs;
        _itemStorage = itemStorage;
        _rng = new Random(seed);
        _speciesStore = speciesStore;
        _attackBuilder = attackBuilder;
        _injuryEffectService = injuryEffectService;
        _injuryDefService = injuryDefService;
        _spawner = new MonsterSpawner(speciesStore, defs, seed, itemStorage, equipService,
            maxMonstersPerRoom, maxMonstersPerCorridor, baseBudget, maxPerLevelOverride);
    }

    /// <summary>Item and part definitions used by this service (combat, equipment, AI).</summary>
    public IDefinitionStore Definitions => _defs;

    /// <summary>All currently tracked monsters (alive and dead).</summary>
    public IReadOnlyList<MonsterInstance> Monsters => _monsters;

    /// <summary>
    /// Records the tile-space offset of the weapon-hand grip from a monster's world centre.
    /// Called each frame by the graphics engine (using cached limb-renderer part anchors) so
    /// weapon-wall collision OBBs are built at the visually correct weapon position.
    /// Pass (0, 0) or omit for monsters without visual hand data.
    /// </summary>
    public void SetMonsterHandTileOffset(EntityId monsterId, float offsetX, float offsetY)
        => _monsterHandTileOffsets[monsterId] = (offsetX, offsetY);

    /// <summary>
    /// Clears all stored monster hand-tile offsets.
    /// Call at the start of each frame (before setting new values) to ensure stale data from
    /// dead or despawned monsters does not persist.
    /// </summary>
    public void ClearMonsterHandTileOffsets()
        => _monsterHandTileOffsets.Clear();

    /// <summary>
    /// All monsters that are alive and active — excludes dead monsters (corpses).
    /// Use this for AI queries, spawning counts, and targeting logic.
    /// </summary>
    public IEnumerable<MonsterInstance> ActiveMonsters
    {
        get
        {
            foreach (var m in _monsters)
            {
                if (m.State == MonsterState.Alive && (m.DeathState is null || !m.DeathState.IsDead))
                    yield return m;
            }
        }
    }

    /// <summary>All dead monsters in the world (corpses).</summary>
    public IReadOnlyList<MonsterInstance> DeadMonsters => _deadMonsters;

    /// <summary>One-shot blood burst requests from combat hits, consumed each frame by the renderer.</summary>
    public IReadOnlyList<HitBloodBurstRequest> PendingHitBursts => _hitBurstRequests;

    /// <summary>Per-frame bleed snapshots for all actively bleeding creatures.</summary>
    public IReadOnlyList<CreatureBleedSnapshot> BleedSnapshots => _bleedSnapshots;

    /// <summary>Clears consumed hit burst requests. Call after the renderer has processed them.</summary>
    public void ClearPendingHitBursts() => _hitBurstRequests.Clear();

    /// <summary>Backing item storage for monster weapons (may be null if not available).</summary>
    public ItemStorageService? ItemStorage => _itemStorage;

    public WorldDropService? WorldDropService { get; set; }

    /// <summary>
    /// Resolves surface vs dungeon for drops when set by gameplay (Graphics session).
    /// </summary>
    public Func<PlacedLocationContext>? ResolveDropLocation { get; set; }

    private DropActorContext BuildDropContext(
        float worldX,
        float worldY,
        int depthLevel,
        int dungeonIndex,
        string speciesId,
        long worldAbsZ = 0) =>
        new(
            worldX,
            worldY,
            depthLevel,
            dungeonIndex,
            string.IsNullOrWhiteSpace(speciesId) ? "generic" : speciesId,
            ResolveDropLocation?.Invoke() ?? PlacedLocationContext.Dungeon,
            worldAbsZ);

    private StatModifierSet GetCreatureInjuryModifiers(CreatureEntity creature)
    {
        if (_injuryEffectService is null || _injuryDefService is null || creature.BodyParts.Count == 0)
            return new StatModifierSet();
        return _injuryEffectService.ComputeEffects(creature, _injuryDefService);
    }

    /// <summary>
    /// Injury modifiers for combat (hit chance, strength scaling). Used by shared melee orchestration.
    /// </summary>
    public StatModifierSet GetCombatInjuryModifiers(CreatureEntity creature) =>
        GetCreatureInjuryModifiers(creature);

    /// <summary>
    /// Applies reactive injury special effects (e.g. forced weapon drop) from a combat outcome.
    /// </summary>
    public void ApplyInjuryDropEffectsFromHit(CombatHitOutcome outcome, CreatureEntity victim, float atX, float atY, int depthLevel)
    {
        if (WorldDropService is null) return;

        InjuryReactiveEffects.TryApplyDropHeldFromOutcome(
            outcome.InjuryEffectsTriggered,
            victim,
            WorldDropService,
            BuildDropContext(
                atX,
                atY,
                depthLevel,
                victim is MonsterInstance monsterVictim ? monsterVictim.DungeonIndex : 0,
                string.IsNullOrEmpty(victim.SpeciesId) ? "generic" : victim.SpeciesId));
    }

    /// <summary>
    /// Spawns initial monsters for a dungeon level using the budget system.
    /// Call once when the player first enters a level.
    /// </summary>
    /// <param name="excludeRoomId">Optional room ID to exclude from spawning (e.g. boss room).</param>
    public void SpawnForLevel(IReadOnlyList<SphereDungeonLayout.RoomInfo> rooms,
        IReadOnlyList<SphereDungeonLayout.CorridorInfo> corridors, int depthLevel,
        int? excludeRoomId = null)
    {
        var spawned = _spawner.SpawnForLevel(rooms, corridors, depthLevel, _monsters, excludeRoomId);
        foreach (var m in spawned)
        {
            _monsters.Add(m);
            _repathTimers.Add(0f);
            // Stagger initial wander so monsters begin moving within 0-1.5 seconds
            _wanderTimers.Add((float)(_rng.NextDouble() * 1.5));
        }
    }

    /// <summary>
    /// Registers dungeon scenarios so the service can detect boss deaths and trigger completion.
    /// </summary>
    public void RegisterScenarios(IEnumerable<DungeonScenario> scenarios)
    {
        _activeScenarios.Clear();
        foreach (var s in scenarios)
            _activeScenarios.Add(s);
    }

    /// <summary>
    /// Spawns a boss monster for the given scenario and links it to the objective.
    /// </summary>
    public MonsterInstance SpawnBossForScenario(
        DungeonScenario scenario,
        SphereDungeonLayout.RoomInfo bossRoom,
        int depthLevel)
    {
        var bossName = OrcNameGenerator.GenerateBossName(_rng, _usedBossNames);
        var boss = _spawner.SpawnBoss(bossRoom, depthLevel, bossName);

        scenario.Objective.TargetMonsterId = boss.Id;
        scenario.Objective.DisplayText = $"Kill {bossName} in {scenario.DungeonName}";
        scenario.BossSpawned = true;
        scenario.BossName = bossName;
        scenario.BossStrength = boss.Strength + boss.Dexterity + boss.Intelligence;

        _monsters.Add(boss);
        _repathTimers.Add(0f);
        _wanderTimers.Add(0f);

        return boss;
    }

    /// <summary>
    /// Main per-frame update. Runs movement every frame for smooth motion, and
    /// throttles expensive AI decisions (vision, state machine, pathfinding) to 10 Hz.
    /// </summary>
    /// <returns>List of monsters that want to attack this frame (caller applies damage to player).</returns>
    public List<MonsterInstance> Update(
        float playerX, float playerY, int playerDepthLevel,
        float deltaTime,
        VoxelGeometryState geometry, long absZ,
        float playerHalfW, float playerHalfD, float playerAngleRad, double playerStrength = 10.0,
        double playerDexterity = 10.0,
        DoorManager? doors = null,
        CelestialBodyState? digState = null,
        int playerDungeonIndex = -1)
    {
        var attackers = new List<MonsterInstance>();

        // ── Phase 1: Simulation tiers (runs every frame for responsiveness) ──
        for (var i = 0; i < _monsters.Count; i++)
        {
            var m = _monsters[i];
            if (m.State != MonsterState.Alive) continue;

            if (m.DepthLevel != playerDepthLevel)
            {
                m.Tier = SimulationTier.Dormant;
                continue;
            }
            if (playerDungeonIndex >= 0 && m.DungeonIndex != playerDungeonIndex)
            {
                m.Tier = SimulationTier.Dormant;
                continue;
            }

            var dx = m.X - playerX;
            var dy = m.Y - playerY;
            var distSq = dx * dx + dy * dy;

            // Activated-stays-Full rule (spec 2.10.2)
            if (m.EverActivated)
            {
                m.Tier = SimulationTier.Full;
            }
            else if (distSq <= FullTierRange * FullTierRange)
            {
                m.Tier = SimulationTier.Full;
            }
            else if (distSq <= ReducedTierRange * ReducedTierRange)
            {
                m.Tier = SimulationTier.Reduced;
            }
            else
            {
                m.Tier = SimulationTier.Dormant;
            }
        }

        // ── Phase 2: Per-frame movement, timers, and attack execution ──
        for (var i = 0; i < _monsters.Count; i++)
        {
            var m = _monsters[i];
            if (m.State != MonsterState.Alive) continue;

            var injuryMods = GetCreatureInjuryModifiers(m);
            var cannotWalk = injuryMods.SpecialEffects.Contains(InjurySpecialEffectIds.CannotWalk);

            // Build per-monster weapon OBBs for wall collision (optional: only when armed)
            IReadOnlyList<PartRelativeObb>? monsterWeaponObbs = null;
            Func<int, int, bool>? monsterTileCheck = null;
            var monsterWeapon = GetEquippedWeapon(m);
            if (monsterWeapon is not null)
            {
                _monsterHandTileOffsets.TryGetValue(m.Id, out var handOff);
                var widthScale = MathF.Max(MathF.Cos(MathF.Abs(m.GetWeaponHoldTilt(m.DominantHandSideIndex))), 0f);
                monsterWeaponObbs = WeaponWorldObbBuilder.BuildRelativePartObbs(
                    monsterWeapon, _defs, m.FacingAngle, handOff.X, handOff.Y, widthScale);
                var capturedGeometry = geometry;
                var capturedAbsZ = absZ;
                monsterTileCheck = (tx, ty) =>
                    capturedGeometry.IsDug(tx, ty, capturedAbsZ)
                    && !capturedGeometry.IsStairs(tx, ty, capturedAbsZ)
                    && !capturedGeometry.IsShaft(tx, ty, capturedAbsZ);
            }

            var wantsAttack = MonsterAI.UpdateMovement(
                m, playerX, playerY, playerDepthLevel,
                deltaTime, _monsters, doors, absZ, digState,
                injuryMoveSpeedMultiplier: (float)injuryMods.SpeedMultiplier,
                injuryCannotWalk: cannotWalk,
                injuryAttackSpeedMultiplier: (float)injuryMods.AttackSpeedMultiplier,
                meleeReachTiles: GetWeaponReach(m),
                meleeLosGeometry: geometry,
                weaponObbs: monsterWeaponObbs,
                weaponTileCheck: monsterTileCheck);

            if (wantsAttack)
            {
                // Hit/miss is resolved in <see cref="Combat.CreatureMeleeCombatService.ResolveMonsterVsPlayer"/>
                // so misses still produce explicit feedback (sounds, floating text).
                attackers.Add(m);
            }
        }

        // ── Phase 2b: Per-frame monster→player overlap resolution ──
        CollisionService.ResolveMonsterPlayerOverlap(
            _monsters, playerX, playerY, playerHalfW, playerHalfD, playerAngleRad, playerDepthLevel, playerDungeonIndex);

        // Per-frame monster ↔ door panel collision
        if (doors is not null)
        {
            CollisionService.ResolveMonsterDoorPanelCollisions(
                _monsters, doors.AllDoors, playerDepthLevel, absZ);
        }

        // Clamp monsters back to walkable tiles after collision pushes
        ClampMonstersToWalkableTiles(geometry, absZ, playerDepthLevel);

        // ── Phase 3: Throttled AI decisions (vision, state machine, pathfinding) ──
        _aiAccumulator += deltaTime;
        if (_aiAccumulator >= AiUpdateInterval)
        {
            var aiDelta = _aiAccumulator;
            _aiAccumulator = 0f;

            // Build corpse blocking callback for LOS and pathfinding (specs 2.11.3, 2.15.5)
            Func<int, int, bool> isCorpseBlocking = (tx, ty) => IsCorpseStackBlocking(tx, ty, playerDepthLevel);

            for (var i = 0; i < _monsters.Count; i++)
            {
                var m = _monsters[i];
                if (m.State != MonsterState.Alive) continue;

                var repathTimer = _repathTimers[i];
                var wanderTimer = _wanderTimers[i];

                var injForAi = GetCreatureInjuryModifiers(m);
                MonsterAI.UpdateDecisions(
                    m, playerX, playerY, playerDepthLevel,
                    aiDelta, geometry, absZ,
                    ref repathTimer, ref wanderTimer, _rng,
                    _monsters, isCorpseBlocking, doors,
                    injuryAwarenessMultiplier: (float)injForAi.AwarenessMultiplier);

                _repathTimers[i] = repathTimer;
                _wanderTimers[i] = wanderTimer;
            }

            // ── Entity collision resolution (after AI decisions settle positions) ──
            CollisionService.ResolveMonsterMonsterCollisions(_monsters, playerDepthLevel, playerDungeonIndex);
            CollisionService.ResolveMonsterCorpseCollisions(_monsters, _deadMonsters, playerDepthLevel, GetCorpseStackHeight, playerDungeonIndex);

            // Monster ↔ door panel collision (circle-vs-line-segment, same as player)
            if (doors is not null)
            {
                CollisionService.ResolveMonsterDoorPanelCollisions(
                    _monsters, doors.AllDoors, playerDepthLevel, absZ);
            }

            // Clamp monsters back to walkable tiles after collision pushes
            ClampMonstersToWalkableTiles(geometry, absZ, playerDepthLevel);
        }

        // ── Phase 3b: Per-frame bleed tick — drain blood from wounded body parts ──
        for (var i = 0; i < _monsters.Count; i++)
        {
            var m = _monsters[i];
            if (m.State != MonsterState.Alive || m.BodyParts.Count == 0) continue;

            var bleedResult = _bleedService.Update(m, deltaTime);
            if (bleedResult.DeathOccurred)
                m.State = MonsterState.Dead;
        }

        // ── Phase 3c: Build bleed snapshots for all wounded monsters ──
        _bleedSnapshots.Clear();
        for (var i = 0; i < _monsters.Count; i++)
        {
            var m = _monsters[i];
            if (m.State != MonsterState.Alive) continue;

            var bleedRate = m.TotalBleedRate;
            if (bleedRate <= 0.0) continue;

            var totalCuts = 0;
            var totalDeep = 0;
            var hasSeveredStump = false;
            var partBleeds = new List<CreatureBodyPartBleedSnapshot>();
            foreach (var part in m.BodyParts)
            {
                totalCuts += part.CutCount;
                totalDeep += part.DeepWoundCount;
                if (part.IsSevered) hasSeveredStump = true;

                var partBleedRate = part.ActiveBleedRate;
                if (partBleedRate <= 0.0)
                    continue;

                var sourcePart = ResolveBleedSourcePart(m.BodyParts, part);
                partBleeds.Add(new CreatureBodyPartBleedSnapshot(
                    part.ComponentId,
                    part.PartType,
                    part.SideIndex,
                    sourcePart.PartType,
                    sourcePart.SideIndex,
                    m.X,
                    m.Y,
                    partBleedRate,
                    part.CutCount,
                    part.DeepWoundCount,
                    part.IsSevered));
            }

            _bleedSnapshots.Add(new CreatureBleedSnapshot(
                m.Id, m.X, m.Y, m.DepthLevel, m.DungeonIndex,
                bleedRate, totalCuts, totalDeep, hasSeveredStump,
                m.Blood.BloodColorPacked, partBleeds));
        }

        // ── Phase 4: Death → corpse transitions (spec 2.17 stacking) ──
        for (var i = _monsters.Count - 1; i >= 0; i--)
        {
            var m = _monsters[i];
            if (m.State != MonsterState.Dead) continue;

            // Capture exact float death position before corpse snap overwrites m.X/m.Y
            var deathX = m.X;
            var deathY = m.Y;

            // Determine corpse placement tile (stacking: max 3 per tile, 4th slides)
            var (corpseX, corpseY) = FindCorpsePlacement(
                (int)MathF.Round(m.X), (int)MathF.Round(m.Y), m.DepthLevel, geometry, absZ);

            var tileKey = (corpseX, corpseY, m.DepthLevel);
            _corpseStackGrid.TryGetValue(tileKey, out var currentStack);
            var stackHeight = currentStack + 1;
            _corpseStackGrid[tileKey] = stackHeight;

            // Set death state on the monster — it becomes a corpse in-place
            m.X = corpseX;
            m.Y = corpseY;
            m.DeathState ??= new DeathState();
            m.DeathState.IsDead = true;
            m.DeathState.FacingAngleAtDeath = m.FacingAngle;
            m.DeathState.BloodColorPacked = m.Blood.BloodColorPacked;
            m.DeathState.StackHeight = stackHeight;

            // CarriedKeyId stays on MonsterInstance — no transfer needed
            // Drop weapon on death (spec 2.18)
            var mainHandId = m.MainHandItemId;
            if (mainHandId.HasValue && WorldDropService is not null)
            {
                WorldDropService.DropItemById(mainHandId.Value,
                    BuildDropContext(deathX, deathY, m.DepthLevel, m.DungeonIndex, m.SpeciesId));
            }

            // Check if this dead monster is a boss that completes a dungeon objective
            if (m.MonsterTier == MonsterTier.Boss)
            {
                foreach (var scenario in _activeScenarios)
                {
                    if (scenario.IsCompleted) continue;
                    if (scenario.Objective.TargetMonsterId.HasValue &&
                        scenario.Objective.TargetMonsterId.Value == m.Id)
                    {
                        if (scenario.Objective.Complete())
                        {
                            scenario.MarkCompleted();

                            // Generate ingot rewards stored on boss corpse (in ResourceChunks)
                            var rewards = IngotRewardGenerator.Generate(scenario.Difficulty, _defs, _rng);
                            Func<DefinitionId, double> densityRes = matId =>
                                _defs.TryGetMaterial(matId, out var mat2) ? mat2.BaseProps.Density : 7800.0;
                            foreach (var (materialId, weightKg) in rewards)
                            {
                                // Convert weight to a small cube dimension (approximate)
                                var density = densityRes(materialId);
                                var volume = density > 0 ? weightKg / density : 0.001;
                                var dim = Math.Pow(volume, 1.0 / 3.0);
                                var chunk = new ResourceChunkEntity(
                                    materialId, dim, dim, dim,
                                    purity: 0.9 + _rng.NextDouble() * 0.1,
                                    yield: 1.0,
                                    densityResolver: densityRes)
                                {
                                    X = m.X,
                                    Y = m.Y,
                                    Z = m.Z,
                                    IsActive = true
                                };
                                m.AddResourceChunk(chunk);
                            }

                            DungeonObjectiveCompleted?.Invoke(scenario);
                        }
                        break;
                    }
                }
            }

            // Move to dead monsters list
            _deadMonsters.Add(m);
            _monsters.RemoveAt(i);
            _repathTimers.RemoveAt(i);
            _wanderTimers.RemoveAt(i);
        }

        // ── Phase 5: Corpse cleanup — only remove destroyed corpses (spec 2.18) ──
        for (var i = _deadMonsters.Count - 1; i >= 0; i--)
        {
            var c = _deadMonsters[i];

            if (!c.IsActive) // Only remove when destroyed by player
            {
                // Drop all carried items on the floor
                if (c.CarriedKeyId.HasValue && WorldDropService is not null)
                {
                    WorldDropService.DropItemById(c.CarriedKeyId.Value,
                        BuildDropContext(c.X, c.Y, c.DepthLevel, c.DungeonIndex, c.SpeciesId));
                }

                // Spill all carried chunks onto the floor
                if (digState is not null)
                {
                    foreach (var chunk in c.ResourceChunks.Values)
                    {
                        chunk.X = c.X + (float)(_rng.NextDouble() - 0.5) * 1.0f;
                        chunk.Y = c.Y + (float)(_rng.NextDouble() - 0.5) * 1.0f;
                        chunk.IsActive = true;
                        digState.ResourceChunks.Add(chunk);
                    }
                    c.ClearResourceChunks();
                }

                // Decrement stack grid
                var key = ((int)MathF.Round(c.X), (int)MathF.Round(c.Y), c.DepthLevel);
                if (_corpseStackGrid.TryGetValue(key, out var h) && h > 0)
                {
                    if (h <= 1)
                        _corpseStackGrid.Remove(key);
                    else
                        _corpseStackGrid[key] = h - 1;
                }
                _deadMonsters.RemoveAt(i);
            }
        }

        // ── Phase 6: (reserved) ──

        return attackers;
    }

    /// <summary>
    /// Loads previously saved monsters into the service (for save/load support).
    /// </summary>
    public void LoadMonsters(IEnumerable<MonsterInstance> monsters)
    {
        foreach (var m in monsters)
        {
            _monsters.Add(m);
            _repathTimers.Add(0f);
            _wanderTimers.Add(0f);
        }
    }

    /// <summary>
    /// Loads previously saved dead monsters into the service (for save/load support).
    /// </summary>
    public void LoadDeadMonsters(IEnumerable<MonsterInstance> deadMonsters)
    {
        foreach (var m in deadMonsters)
            _deadMonsters.Add(m);
        RebuildCorpseStackGrid();
    }

    /// <summary>
    /// Tries to hit the nearest attackable dead monster within melee range of the player.
    /// Applies damage and increments the corpse's HitCount for blood splatter visuals.
    /// Returns the dead monster and actual damage dealt, or null if no corpse was in range.
    /// </summary>
    public (MonsterInstance Corpse, double Dealt)? TryAttackNearestCorpse(
        float playerX, float playerY, int playerDepthLevel,
        double damage, float meleeRange = 2.0f)
    {
        MonsterInstance? best = null;
        float bestDistSq = meleeRange * meleeRange;

        for (var i = 0; i < _deadMonsters.Count; i++)
        {
            var c = _deadMonsters[i];
            if (!c.IsCorpseAttackable || c.DepthLevel != playerDepthLevel)
                continue;

            var dx = c.X - playerX;
            var dy = c.Y - playerY;
            var distSq = dx * dx + dy * dy;

            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = c;
            }
        }

        if (best is null)
            return null;

        if (best.DeathState is not null)
            best.DeathState.HitCount++;

        var dealt = best.ApplyDamage(damage);
        return (best, dealt);
    }

    /// <summary>
    /// Returns all alive monsters for serialization.
    /// </summary>
    public IReadOnlyList<MonsterInstance> GetMonstersForSave() => _monsters;

    /// <summary>
    /// Returns all dead monsters for serialization.
    /// </summary>
    public IReadOnlyList<MonsterInstance> GetDeadMonstersForSave() => _deadMonsters;

    /// <summary>
    /// Returns the corpse stack height at a given tile (spec 2.17).
    /// Stacks of 2-3 block LOS and pathfinding.
    /// </summary>
    public int GetCorpseStackHeight(int tileX, int tileY, int depthLevel)
    {
        _corpseStackGrid.TryGetValue((tileX, tileY, depthLevel), out var h);
        return h;
    }

    /// <summary>
    /// Returns true if a corpse stack at the given tile is tall enough to block LOS/pathfinding (≥ 2).
    /// </summary>
    public bool IsCorpseStackBlocking(int tileX, int tileY, int depthLevel)
    {
        return GetCorpseStackHeight(tileX, tileY, depthLevel) >= 2;
    }

    /// <summary>
    /// Creates an entity collision resolver callback for <see cref="SegmentWorld.EntityCollisionCallback"/>.
    /// Handles player↔monster (strength-based push), player↔corpse (speed bump / blocking),
    /// and player↔door-panel (line-segment push-out).
    /// </summary>
    /// <param name="playerStrength">Player's Strength stat.</param>
    /// <param name="playerDepthLevel">Current dungeon depth level index.</param>
    /// <param name="segOffsetX">Segment origin X in absolute tile coords (segX * segSize).</param>
    /// <param name="segOffsetY">Segment origin Y in absolute tile coords (segY * segSize).</param>
    /// <param name="doors">Door instances to collide with, or null to skip door collision.</param>
    /// <param name="absZ">Absolute Z level for door collision filtering.</param>
    public EntityCollisionResolver CreatePlayerCollisionResolver(
        double playerStrength, int playerDepthLevel,
        float segOffsetX, float segOffsetY,
        IReadOnlyCollection<DoorInstance>? doors = null, long absZ = 0,
        Func<(float halfW, float halfD)>? getPlayerTileHalfExtents = null,
        Func<float>? getPlayerAngleRad = null,
        int playerDungeonIndex = -1)
    {
        return (newX, newY, prevX, prevY, collisionRadius) =>
        {
            // Convert player local tile coords → absolute (monsters/corpses use absolute)
            var absNewX = newX + segOffsetX;
            var absNewY = newY + segOffsetY;
            var absPrevX = prevX + segOffsetX;
            var absPrevY = prevY + segOffsetY;

            var (phw, phd) = getPlayerTileHalfExtents?.Invoke()
                ?? (collisionRadius, collisionRadius);
            var pAng = getPlayerAngleRad?.Invoke() ?? 0f;

            // Player ↔ monster (strength-based push)
            CollisionService.ResolvePlayerMonsterCollisions(
                ref absNewX, ref absNewY, phw, phd, pAng, playerStrength,
                _monsters, playerDepthLevel, playerDungeonIndex);

            // Player ↔ door panel (line-segment push-out) — conservative circle via collisionRadius
            if (doors is not null)
            {
                CollisionService.ResolvePlayerDoorPanelCollisions(
                    ref absNewX, ref absNewY, collisionRadius, doors, absZ);
            }

            // Player ↔ corpse (speed bump / blocking)
            var corpseResult = CollisionService.ResolvePlayerCorpseCollisions(
                absNewX, absNewY, absPrevX, absPrevY, phw, phd, pAng,
                _deadMonsters, playerDepthLevel,
                GetCorpseStackHeight, playerDungeonIndex);

            // Convert result back to local tile coords
            return new PlayerCollisionResult
            {
                X = corpseResult.X - segOffsetX,
                Y = corpseResult.Y - segOffsetY,
                SpeedMultiplier = corpseResult.SpeedMultiplier,
                ScaleMultiplier = corpseResult.ScaleMultiplier,
                Blocked = corpseResult.Blocked
            };
        };
    }

    // ── Blood burst requests from combat ──────────────────────────────

    /// <summary>
    /// Queues a blood burst particle request at the given position.
    /// Called on any successful combat hit; the rendering layer consumes these each frame.
    /// </summary>
    public void AddHitBurst(float x, float y, int depthLevel, int dungeonIndex,
        double damageDealt, float targetMaxHealth, uint bloodColorPacked = 0xFF0000FF)
    {
        var ratio = targetMaxHealth > 0f ? damageDealt / targetMaxHealth : 0.5;
        var woundType = ratio >= 0.30
            ? WoundSeverity.DeepWound
            : ratio >= 0.10
                ? WoundSeverity.Cut
                : WoundSeverity.Scratch;

        _hitBurstRequests.Add(new HitBloodBurstRequest(
            x, y, depthLevel, dungeonIndex, ratio, woundType, bloodColorPacked));
    }

    // ── Corpse placement with stacking (spec 2.17) ──────────────────

    /// <summary>
    /// Finds the best tile to place a new corpse. If the death tile already has 3 corpses,
    /// tries sliding to an adjacent open tile with a lower stack. Falls back to death tile.
    /// </summary>
    private (int X, int Y) FindCorpsePlacement(int deathX, int deathY, int depthLevel,
        VoxelGeometryState geometry, long absZ)
    {
        var key = (deathX, deathY, depthLevel);
        _corpseStackGrid.TryGetValue(key, out var currentStack);

        if (currentStack < 3)
            return (deathX, deathY);

        // 4th corpse — try sliding to adjacent open tile with the lowest stack
        int bestX = deathX, bestY = deathY;
        var bestStack = currentStack;

        ReadOnlySpan<(int Dx, int Dy)> dirs = [(1, 0), (-1, 0), (0, 1), (0, -1)];
        foreach (var (dx, dy) in dirs)
        {
            var nx = deathX + dx;
            var ny = deathY + dy;

            if (!geometry.IsDug(nx, ny, absZ))
                continue;

            var neighborKey = (nx, ny, depthLevel);
            _corpseStackGrid.TryGetValue(neighborKey, out var neighborStack);

            if (neighborStack < bestStack)
            {
                bestStack = neighborStack;
                bestX = nx;
                bestY = ny;
            }
        }

        return (bestX, bestY);
    }

    /// <summary>
    /// Rebuilds the corpse stack grid from the current corpse list.
    /// Call after loading corpses from a save file.
    /// </summary>
    private void RebuildCorpseStackGrid()
    {
        _corpseStackGrid.Clear();
        foreach (var c in _deadMonsters)
        {
            if (!c.IsActive) continue;
            var key = ((int)MathF.Round(c.X), (int)MathF.Round(c.Y), c.DepthLevel);
            _corpseStackGrid.TryGetValue(key, out var h);
            _corpseStackGrid[key] = h + 1;
        }
    }

    /// <summary>
    /// After collision resolution pushes, checks every alive monster on the given depth level
    /// and (a) snaps any that ended up fully inside a wall to the nearest walkable tile, and
    /// (b) pushes monsters whose collision radius extends into a neighbouring wall tile back
    /// so they stay within walkable bounds (prevents edge clipping).
    /// </summary>
    private void ClampMonstersToWalkableTiles(VoxelGeometryState geometry, long absZ, int depthLevel)
    {
        for (var i = 0; i < _monsters.Count; i++)
        {
            var m = _monsters[i];
            if (m.State != MonsterState.Alive || m.DepthLevel != depthLevel)
                continue;

            var tileX = (int)MathF.Round(m.X);
            var tileY = (int)MathF.Round(m.Y);

            var tileWalkable = geometry.IsDug(tileX, tileY, absZ)
                && !geometry.IsStairs(tileX, tileY, absZ)
                && !geometry.IsShaft(tileX, tileY, absZ);

            if (!tileWalkable)
            {
                // Monster centre is in a non-walkable tile — push to nearest walkable neighbour
                var bestDistSq = float.MaxValue;
                float bestX = m.X, bestY = m.Y;

                for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var nx = tileX + dx;
                    var ny = tileY + dy;

                    if (!geometry.IsDug(nx, ny, absZ)
                        || geometry.IsStairs(nx, ny, absZ)
                        || geometry.IsShaft(nx, ny, absZ))
                        continue;

                    var ddx = nx - m.X;
                    var ddy = ny - m.Y;
                    var distSq = ddx * ddx + ddy * ddy;

                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestX = nx;
                        bestY = ny;
                    }
                }

                m.X = bestX;
                m.Y = bestY;
                continue;
            }

            // Radius-aware edge clamping: push the monster out of any neighbouring
            // non-walkable tile that its collision circle overlaps.
            var radius = m.CollisionRadius;

            // Check left neighbour
            var leftTileX = tileX - 1;
            if (!IsWalkable(geometry, leftTileX, tileY, absZ))
            {
                var wallEdge = tileX - 0.5f; // right edge of the wall tile
                if (m.X - radius < wallEdge)
                    m.X = wallEdge + radius;
            }

            // Check right neighbour
            var rightTileX = tileX + 1;
            if (!IsWalkable(geometry, rightTileX, tileY, absZ))
            {
                var wallEdge = tileX + 0.5f; // left edge of the wall tile
                if (m.X + radius > wallEdge)
                    m.X = wallEdge - radius;
            }

            // Check top neighbour
            var topTileY = tileY - 1;
            if (!IsWalkable(geometry, tileX, topTileY, absZ))
            {
                var wallEdge = tileY - 0.5f;
                if (m.Y - radius < wallEdge)
                    m.Y = wallEdge + radius;
            }

            // Check bottom neighbour
            var bottomTileY = tileY + 1;
            if (!IsWalkable(geometry, tileX, bottomTileY, absZ))
            {
                var wallEdge = tileY + 0.5f;
                if (m.Y + radius > wallEdge)
                    m.Y = wallEdge - radius;
            }
        }
    }

    /// <summary>
    /// Returns true if the given tile is walkable (dug, not stairs, not shaft).
    /// </summary>
    private static bool IsWalkable(VoxelGeometryState geometry, int x, int y, long absZ)
    {
        return geometry.IsDug(x, y, absZ)
            && !geometry.IsStairs(x, y, absZ)
            && !geometry.IsShaft(x, y, absZ);
    }

    /// <summary>
    /// Result of a player-initiated melee attack on a dead monster (corpse).
    /// </summary>
    public readonly record struct AttackCorpseResult(
        MonsterInstance Corpse,
        double Dealt,
        float WorldX,
        float WorldY,
        bool WasDestroyed);

    /// <summary>
    /// Attempts a player melee attack against the nearest attackable dead monster.
    /// Returns a result with hit position for the caller to apply GFX/sound,
    /// or null if no corpse was in range.
    /// </summary>
    public AttackCorpseResult? TryPlayerAttackCorpse(
        float playerAbsX, float playerAbsY, int depthLevel, double damage)
    {
        if (damage <= 0) return null;

        var hit = TryAttackNearestCorpse(playerAbsX, playerAbsY, depthLevel, damage);
        if (hit is null) return null;

        var (corpse, dealt) = hit.Value;

        AddHitBurst(corpse.X, corpse.Y, depthLevel, corpse.DungeonIndex,
            dealt, corpse.MaxHealth, corpse.Blood.BloodColorPacked);

        return new AttackCorpseResult(corpse, dealt, corpse.X, corpse.Y, !corpse.IsActive);
    }

    /// <summary>
    /// If the provided <see cref="CelestialBodyState"/> contains previously saved monsters,
    /// loads them into this service. Runtime properties are persisted on the instance so
    /// no Config re-attachment is needed.
    /// Returns true if any monsters were restored (caller should skip fresh spawning).
    /// </summary>
    public bool RestoreFromDigState(CelestialBodyState digState)
    {
        if (HasRestoredWorldEntitiesFromDigState)
            return _monsters.Count > 0 || _deadMonsters.Count > 0;

        if (digState.Monsters.Count == 0 && digState.DeadMonsters.Count == 0)
            return false;

        LoadMonsters(digState.Monsters);
        LoadDeadMonsters(digState.DeadMonsters);

        // Clear the transient bridge lists so they don't persist into the next save
        // without being refreshed by PersistToDigState().
        digState.Monsters.Clear();
        digState.DeadMonsters.Clear();
        digState.DroppedItems.Clear();

        HasRestoredWorldEntitiesFromDigState = true;
        return true;
    }

    /// <summary>
    /// Creates key <see cref="Items.Instances.ItemInstance"/> objects for each locked door
    /// on the given level and distributes them among live monsters (corpse loot) and floor
    /// drops (spec 1.4). Called once per level on first visit.
    /// </summary>
    /// <param name="digState">The current celestial body state containing door definitions.</param>
    /// <param name="layout">The dungeon layout for the current body.</param>
    /// <param name="depthLevel">The depth level index being populated.</param>
    /// <param name="itemStorage">Storage used to register created key items.</param>
    public void SpawnKeysForLevel(
        CelestialBodyState digState,
        SphereDungeonLayout layout,
        int depthLevel,
        ItemStorageService itemStorage)
    {
        var lockedDoors = new List<DoorInstance>();
        foreach (var door in digState.Doors.AllDoors)
        {
            if (!door.IsLocked || !door.LinkedKeyId.HasValue) continue;
            var doorLevel = layout.ResolveLevelIndex(door.AbsZ);
            if (doorLevel == depthLevel)
                lockedDoors.Add(door);
        }

        if (lockedDoors.Count == 0) return;

        var levelRooms = new List<SphereDungeonLayout.RoomInfo>();
        foreach (var room in layout.Rooms)
        {
            if (room.LevelIndex == depthLevel)
                levelRooms.Add(room);
        }

        var eligibleMonsters = new List<MonsterInstance>();
        foreach (var m in _monsters)
        {
            if (m.DepthLevel == depthLevel && m.State == MonsterState.Alive && !m.CarriedKeyId.HasValue)
                eligibleMonsters.Add(m);
        }

        var rng = new Random(depthLevel * 7919 + System.Environment.TickCount);
        var usedDropPositions = new HashSet<(int, int)>();

        foreach (var door in lockedDoors)
        {
            var keyId = door.LinkedKeyId!.Value;

            if (itemStorage.GetItem(keyId) is not null)
                continue;

            var rootPartId = EntityId.New();
            var keyItem = new Items.Instances.ItemInstance(
                new Items.Common.SchemaVersion(1),
                new Items.Common.DefinitionVersion("1.0"),
                keyId,
                rootPartId)
            {
                Name = "Dungeon Key",
                LifecycleState = Items.Common.ItemLifecycleState.Finalized
            };
            keyItem.Tags.Add("key");

            var keyGraphicIndex = Math.Abs(keyId.Value.GetHashCode()) % 3;
            keyItem.Tags.Add($"KeyGraphic:{keyGraphicIndex}");

            var keyScale = 0.12f + (float)(rng.NextDouble() * 0.07);
            var keyPart = new ItemPartComponent(
                rootPartId,
                new DefinitionId("key"),
                new DefinitionId("mat_iron"),
                mq: 50, aq: 50,
                Transform3D.From2D(new Items.Common.Transform2D(0, 0, 0, keyScale, keyScale)),
                new Items.Common.DurabilityState(1.0),
                new Items.Common.InstabilityState(0),
                width: 0.02, height: 0.03, depth: 0.005);
            keyItem.Parts[rootPartId] = keyPart;

            itemStorage.StoreItem(keyItem);

            var placeOnMonster = eligibleMonsters.Count > 0 && rng.Next(2) == 0;

            if (placeOnMonster)
            {
                var idx = rng.Next(eligibleMonsters.Count);
                eligibleMonsters[idx].CarriedKeyId = keyId;
                eligibleMonsters.RemoveAt(idx);
            }
            else
            {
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
                    dropX = door.AbsX + rng.Next(-3, 4);
                    dropY = door.AbsY + rng.Next(-3, 4);
                }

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

                if (WorldDropService is not null)
                    WorldDropService.DropItemById(
                        keyId,
                        BuildDropContext(dropX, dropY, depthLevel, 0, "key"));
            }
        }
    }

    /// <summary>
    /// Copies the current monster, corpse, and dropped-item lists into the provided
    /// <see cref="CelestialBodyState"/> so they survive a dig-state transition or save.
    /// </summary>
    public void PersistToDigState(CelestialBodyState digState)
    {
        digState.Monsters.Clear();
        foreach (var m in _monsters)
            digState.Monsters.Add(m);

        digState.DeadMonsters.Clear();
        foreach (var c in _deadMonsters)
            digState.DeadMonsters.Add(c);

        PersistCorpseResourceChunksToFloor(digState);

        digState.DroppedItems.Clear();
    }

    /// <summary>
    /// Copies resource chunks still attached to corpses onto the body's floor chunk list so they survive save.
    /// </summary>
    private void PersistCorpseResourceChunksToFloor(CelestialBodyState digState)
    {
        var existingIds = new HashSet<Guid>();
        foreach (var chunk in digState.ResourceChunks)
            existingIds.Add(chunk.Id.Value);

        foreach (var corpse in _deadMonsters)
        {
            foreach (var chunk in corpse.ResourceChunks.Values)
            {
                if (!existingIds.Add(chunk.Id.Value))
                    continue;

                chunk.X = corpse.X;
                chunk.Y = corpse.Y;
                chunk.Z = corpse.Z;
                chunk.IsActive = true;
                digState.ResourceChunks.Add(chunk);
            }
        }
    }

    /// <summary>True after <see cref="RestoreFromDigState"/> has hydrated this service from dig state.</summary>
    public bool HasRestoredWorldEntitiesFromDigState { get; private set; }

    public void ResetWorldEntityRestoreState() => HasRestoredWorldEntitiesFromDigState = false;

    /// <summary>
    /// Builds a weapon-based <see cref="CombatAttackResult"/> for a creature using
    /// <see cref="CombatAttackBuilder"/>. Returns null if the creature has no weapon
    /// or the builder is not available.
    /// </summary>
    public CombatAttackResult? BuildCreatureAttack(Physical.CreatureEntity creature)
    {
        if (_attackBuilder is null || _itemStorage is null) return null;
        var weaponId = creature.MainHandItemId;
        if (!weaponId.HasValue) return null;
        var weapon = _itemStorage.GetItem(weaponId.Value);
        if (weapon is null) return null;
        var roll = _rng.Next();
        return _attackBuilder.Build(weapon, creature, _defs, roll);
    }

    /// <summary>
    /// Builds a weapon-based attack using an explicit contacting weapon part selected by
    /// external hitbox overlap resolution. Returns null if the creature has no equipped weapon
    /// or attack builder dependencies are unavailable.
    /// </summary>
    public CombatAttackResult? BuildCreatureAttackForContactPart(Physical.CreatureEntity creature, EntityId contactPartId)
    {
        if (_attackBuilder is null || _itemStorage is null) return null;
        var weaponId = creature.MainHandItemId;
        if (!weaponId.HasValue) return null;
        var weapon = _itemStorage.GetItem(weaponId.Value);
        if (weapon is null) return null;
        return _attackBuilder.BuildForContactPart(weapon, creature, _defs, contactPartId);
    }

    /// <summary>
    /// Returns the currently equipped main-hand weapon item, or null when unavailable.
    /// </summary>
    public Items.Instances.ItemInstance? GetEquippedWeapon(Physical.CreatureEntity creature)
    {
        if (_itemStorage is null)
            return null;
        var weaponId = creature.MainHandItemId;
        if (!weaponId.HasValue)
            return null;
        return _itemStorage.GetItem(weaponId.Value);
    }

    /// <summary>
    /// Returns the <see cref="Items.Derived.ItemDerivedStats.HandlingDemand"/> for the
    /// creature's equipped weapon, or 0.0 if unarmed / services unavailable.
    /// </summary>
    public double GetWeaponHandlingDemand(Physical.CreatureEntity creature)
    {
        if (_attackBuilder is null || _itemStorage is null) return 0.0;
        var weaponId = creature.MainHandItemId;
        if (!weaponId.HasValue) return 0.0;
        var weapon = _itemStorage.GetItem(weaponId.Value);
        if (weapon is null) return 0.0;
        // Compute derived stats just for handling demand (lightweight — no contact roll needed)
        var derived = _attackBuilder.ComputeDerivedOnly(weapon, creature, _defs);
        return derived?.HandlingDemand ?? 0.0;
    }

    /// <summary>
    /// Returns the weapon reach in tiles for the creature's equipped weapon.
    /// Falls back to <see cref="MonsterInstance.AttackRange"/> for monsters, or <c>2f</c> tiles
    /// for other creatures (e.g. player) when no weapon or derived reach is unavailable.
    /// </summary>
    public float GetWeaponReach(Physical.CreatureEntity creature)
    {
        var fallback = creature is MonsterInstance mi ? mi.AttackRange : 2f;
        if (_attackBuilder is null || _itemStorage is null) return fallback;
        var weaponId = creature.MainHandItemId;
        if (!weaponId.HasValue) return fallback;
        var weapon = _itemStorage.GetItem(weaponId.Value);
        if (weapon is null) return fallback;
        var derived = _attackBuilder.ComputeDerivedOnly(weapon, creature, _defs);
        var reach = derived?.WeaponReachTiles ?? 0.0;
        return reach > 0.0 ? (float)reach : fallback;
    }

    /// <summary>
    /// When the wielder's held weapon is no longer usable for melee, converts it to scrap,
    /// releases the hand, and drops it into the world if <see cref="WorldDropService"/> is set.
    /// </summary>
    /// <returns>True when a weapon was finalized and dropped.</returns>
    public bool TryFinalizeHeldWeaponAsScrapDrop(CreatureEntity wielder, in DropActorContext dropContext)
    {
        if (_itemStorage is null || WorldDropService is null)
            return false;

        var heldId = wielder.MainHandItemId;
        if (!heldId.HasValue)
            return false;

        var weapon = _itemStorage.GetItem(heldId.Value);
        if (weapon is null || WeaponMeleeUsability.IsWeaponUsableForMelee(weapon))
            return false;

        if (!weapon.IsScrap)
        {
            weapon.IsScrap = true;
            weapon.PhysicalLifecycleState = LifecycleState.Destroyed;
            weapon.IsWearable = false;
            if (weapon.LifecycleState != ItemLifecycleState.Broken)
                weapon.LifecycleState = ItemLifecycleState.Broken;
        }

        wielder.TryReleaseItem(weapon.ItemId);
        WorldDropService.DropItem(weapon, dropContext);
        return true;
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
}

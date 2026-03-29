using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>
/// Top-level orchestrator for the monster system. Manages the active monster list,
/// corpse list, spawning, per-tick AI updates, simulation tier assignment,
/// death → corpse transitions, and corpse aging/cleanup.
/// </summary>
public sealed class MonsterService
{
    // ── Simulation tier distance thresholds (in tiles) ──────────────
    private const float FullTierRange = 20f;
    private const float ReducedTierRange = 50f;

    private readonly List<MonsterInstance> _monsters = [];
    private readonly List<CorpseEntity> _corpses = [];
    private readonly MonsterSpawner _spawner;
    private readonly IDefinitionStore _defs;
    private readonly ItemStorageService? _itemStorage;
    private readonly IReadOnlyList<MonsterConfig> _species;
    private readonly Random _rng;

    // Per-monster AI timers (indexed by position in _monsters list — rebuilt on spawn)
    private readonly List<float> _repathTimers = [];
    private readonly List<float> _wanderTimers = [];

    public MonsterService(IReadOnlyList<MonsterConfig> species, IDefinitionStore defs, int seed,
        ItemStorageService? itemStorage = null)
    {
        _defs = defs;
        _itemStorage = itemStorage;
        _species = species;
        _rng = new Random(seed);
        _spawner = new MonsterSpawner(species, defs, seed, itemStorage);
    }

    /// <summary>All currently tracked monsters (alive and dead).</summary>
    public IReadOnlyList<MonsterInstance> Monsters => _monsters;

    /// <summary>All active corpses in the world.</summary>
    public IReadOnlyList<CorpseEntity> Corpses => _corpses;

    /// <summary>Backing item storage for monster weapons (may be null if not available).</summary>
    public ItemStorageService? ItemStorage => _itemStorage;

    /// <summary>
    /// Returns a dictionary mapping SpeciesId → MonsterConfig for all registered species.
    /// Used to re-attach Config references when restoring monsters from a save.
    /// </summary>
    public Dictionary<string, MonsterConfig> GetConfigBySpecies()
    {
        var dict = new Dictionary<string, MonsterConfig>(_species.Count);
        foreach (var cfg in _species)
            dict[cfg.SpeciesId] = cfg;
        return dict;
    }

    /// <summary>
    /// Spawns initial monsters for a dungeon level. Call once when the player first enters a level.
    /// </summary>
    public void SpawnForLevel(IReadOnlyList<SphereDungeonLayout.RoomInfo> rooms, int depthLevel)
    {
        var spawned = _spawner.SpawnForLevel(rooms, depthLevel, _monsters);
        foreach (var m in spawned)
        {
            _monsters.Add(m);
            _repathTimers.Add(0f);
            _wanderTimers.Add(0f);
        }
    }

    /// <summary>
    /// Main per-frame update. Runs the full monster update loop:
    /// 1. Assign simulation tiers
    /// 2. Update AI for alive monsters
    /// 3. Collect attack intents
    /// 4. Handle death → corpse transitions
    /// 5. Age and clean up corpses
    /// </summary>
    /// <param name="playerX">Player world X.</param>
    /// <param name="playerY">Player world Y.</param>
    /// <param name="playerDepthLevel">Player's current depth level.</param>
    /// <param name="deltaTime">Frame delta time in seconds.</param>
    /// <param name="geometry">Voxel geometry for pathfinding.</param>
    /// <param name="absZ">Absolute Z coordinate of the player's depth level.</param>
    /// <returns>List of monsters that want to attack this frame (caller applies damage to player).</returns>
    public List<MonsterInstance> Update(
        float playerX, float playerY, int playerDepthLevel,
        float deltaTime,
        VoxelGeometryState geometry, long absZ)
    {
        var attackers = new List<MonsterInstance>();

        // ── Phase 1: Simulation tiers ───────────────────────────────
        for (var i = 0; i < _monsters.Count; i++)
        {
            var m = _monsters[i];
            if (m.State != MonsterState.Alive) continue;

            if (m.DepthLevel != playerDepthLevel)
            {
                m.Tier = SimulationTier.Dormant;
                continue;
            }

            var dx = m.X - playerX;
            var dy = m.Y - playerY;
            var distSq = dx * dx + dy * dy;

            if (distSq <= FullTierRange * FullTierRange)
                m.Tier = SimulationTier.Full;
            else if (distSq <= ReducedTierRange * ReducedTierRange)
                m.Tier = SimulationTier.Reduced;
            else
                m.Tier = SimulationTier.Dormant;
        }

        // ── Phase 2 & 3: AI update + attack collection ──────────────
        for (var i = 0; i < _monsters.Count; i++)
        {
            var m = _monsters[i];
            if (m.State != MonsterState.Alive) continue;

            var repathTimer = _repathTimers[i];
            var wanderTimer = _wanderTimers[i];

            var wantsAttack = MonsterAI.Update(
                m, playerX, playerY, playerDepthLevel,
                deltaTime, geometry, absZ,
                ref repathTimer, ref wanderTimer, _rng);

            _repathTimers[i] = repathTimer;
            _wanderTimers[i] = wanderTimer;

            if (wantsAttack)
                attackers.Add(m);
        }

        // ── Phase 4: Death → corpse transitions ─────────────────────
        for (var i = _monsters.Count - 1; i >= 0; i--)
        {
            var m = _monsters[i];
            if (m.State != MonsterState.Dead) continue;

            var config = m.Config;
            if (config is null) continue;

            // Create corpse at death position
            _corpses.Add(new CorpseEntity
            {
                X = m.X,
                Y = m.Y,
                DepthLevel = m.DepthLevel,
                SpeciesId = m.SpeciesId,
                DeadSpritePath = config.DeadSpritePath,
                LootMaterialId = config.LootMaterialId,
                LootCount = config.LootCount,
                FacingAngle = m.FacingAngle,
                Age = 0f
            });

            // Remove the dead monster from the active list
            _monsters.RemoveAt(i);
            _repathTimers.RemoveAt(i);
            _wanderTimers.RemoveAt(i);
        }

        // ── Phase 5: Corpse aging / cleanup ─────────────────────────
        for (var i = _corpses.Count - 1; i >= 0; i--)
        {
            var c = _corpses[i];
            c.Age += deltaTime;

            if (!c.IsActive || c.Age >= c.MaxAge)
            {
                _corpses.RemoveAt(i);
            }
        }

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
    /// Loads previously saved corpses into the service (for save/load support).
    /// </summary>
    public void LoadCorpses(IEnumerable<CorpseEntity> corpses)
    {
        foreach (var c in corpses)
            _corpses.Add(c);
    }

    /// <summary>
    /// Tries to hit the nearest alive monster within melee range of the player.
    /// Returns the monster and actual damage dealt, or null if no monster was in range.
    /// </summary>
    /// <param name="playerX">Player world X.</param>
    /// <param name="playerY">Player world Y.</param>
    /// <param name="playerDepthLevel">Player's current depth level index.</param>
    /// <param name="damage">Raw damage to apply.</param>
    /// <param name="meleeRange">Maximum range in tiles for melee attack.</param>
    public (MonsterInstance Monster, double Dealt)? TryAttackNearest(
        float playerX, float playerY, int playerDepthLevel,
        double damage, float meleeRange = 2.0f)
    {
        MonsterInstance? best = null;
        float bestDistSq = meleeRange * meleeRange;

        for (var i = 0; i < _monsters.Count; i++)
        {
            var m = _monsters[i];
            if (m.State != MonsterState.Alive || m.DepthLevel != playerDepthLevel)
                continue;

            var dx = m.X - playerX;
            var dy = m.Y - playerY;
            var distSq = dx * dx + dy * dy;

            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = m;
            }
        }

        if (best is null)
            return null;

        var dealt = best.ApplyDamage(damage);
        return (best, dealt);
    }

    /// <summary>
    /// Returns all alive monsters for serialization.
    /// </summary>
    public IReadOnlyList<MonsterInstance> GetMonstersForSave() => _monsters;

    /// <summary>
    /// Returns all active corpses for serialization.
    /// </summary>
    public IReadOnlyList<CorpseEntity> GetCorpsesForSave() => _corpses;
}

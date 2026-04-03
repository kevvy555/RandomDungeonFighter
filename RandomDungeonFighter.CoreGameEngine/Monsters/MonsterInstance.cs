using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>
/// Lifecycle state of an individual monster instance.
/// </summary>
public enum MonsterState
{
    /// <summary>Alive and active in the world.</summary>
    Alive,

    /// <summary>Dead — corpse may still be visible.</summary>
    Dead
}

/// <summary>
/// AI behavioural mode that drives the monster's decision-making each tick.
/// Matches the explicit state machine defined in the Phase 1 spec (2.14.2).
/// </summary>
public enum AiBehavior
{
    /// <summary>Standing still — no threat detected, between wander decisions.</summary>
    Idle,

    /// <summary>Wandering within assigned room or corridor.</summary>
    Wander,

    /// <summary>Investigating a noise or last-known position (future-facing, kept for later).</summary>
    Investigate,

    /// <summary>Actively chasing a visible target.</summary>
    Chase,

    /// <summary>In melee range and attacking.</summary>
    Attack,

    /// <summary>Recovering stamina after combat — retreating a small distance and waiting before re-engaging.</summary>
    CombatRecovery,

    /// <summary>Searching the area after losing sight of the target (20s duration).</summary>
    Search,

    /// <summary>Returning to origin room after giving up the search.</summary>
    Return,

    /// <summary>Dead — no longer processing AI.</summary>
    Dead
}

/// <summary>
/// A single live monster in the dungeon. Extends <see cref="Character"/> for
/// identity, health, equipment, and <see cref="Combat.IDamageable"/> support.
/// Adds monster-specific spatial, AI, and animation state.
/// </summary>
public sealed class MonsterInstance : Character
{
    // ── Species identity ────────────────────────────────────────────
    public string SpeciesId { get; init; } = "";

    // ── Config reference (set at spawn) ─────────────────────────────
    public MonsterConfig? Config { get; set; }

    // ── Spatial ─────────────────────────────────────────────────────
    /// <summary>World X position in tiles (fractional).</summary>
    public float X { get; set; }

    /// <summary>Circle collision radius in tiles (set from <see cref="MonsterConfig.CollisionRadius"/> at spawn).</summary>
    public float CollisionRadius { get; set; } = 0.4f;

    /// <summary>World Y position in tiles (fractional).</summary>
    public float Y { get; set; }

    /// <summary>Dungeon depth level index where this monster resides.</summary>
    public int DepthLevel { get; set; }

    // ── State / AI ──────────────────────────────────────────────────
    public MonsterState State { get; set; } = MonsterState.Alive;
    public AiBehavior Behavior { get; set; } = AiBehavior.Idle;
    public SimulationTier Tier { get; set; } = SimulationTier.Dormant;

    /// <summary>Once activated (entered Full tier), stays Full until death or level exit (spec 2.10.2).</summary>
    public bool EverActivated { get; set; }

    /// <summary>Cooldown timer remaining before the monster can attack again (seconds).</summary>
    public float AttackCooldownRemaining { get; set; }

    /// <summary>Remaining time for the visual weapon swing animation (seconds).</summary>
    public float SwingTimer { get; set; }

    /// <summary>Total duration of the current swing animation (seconds).</summary>
    public float SwingDuration { get; set; }

    /// <summary>Time since death in seconds (used for corpse fade / cleanup).</summary>
    public float TimeSinceDeath { get; set; }

    /// <summary>Distance accumulator for footstep sound triggering (tiles).</summary>
    public float FootstepAccum { get; set; }

    /// <summary>Timer for the current AI state (chase timeout, search duration, etc.).</summary>
    public float StateTimer { get; set; }

    // Stamina uses inherited Character.StaminaCurrent / StaminaMax / StaminaRegenPerSecond

    // ── Origin / spawn context ──────────────────────────────────────
    /// <summary>Center X of the room this monster was spawned in (for room-bound wandering).</summary>
    public float OriginRoomCenterX { get; set; }

    /// <summary>Center Y of the room this monster was spawned in (for room-bound wandering).</summary>
    public float OriginRoomCenterY { get; set; }

    /// <summary>Radius of the origin room in tiles (for room-bound wandering).</summary>
    public int OriginRoomRadius { get; set; }

    /// <summary>True if this monster was spawned in a corridor rather than a room.</summary>
    public bool IsCorridorSpawn { get; set; }

    /// <summary>
    /// Key item ID carried by this monster (null if none). When the monster dies,
    /// this transfers to its <see cref="CorpseEntity"/>. The player can loot the
    /// key by right-clicking the corpse.
    /// </summary>
    public EntityId? CarriedKeyId { get; set; }

    // ── Pathfinding ─────────────────────────────────────────────────
    /// <summary>Current path the monster is following (tile coordinates).</summary>
    public (int X, int Y)[]? CurrentPath { get; set; }

    /// <summary>Index into <see cref="CurrentPath"/> for the next waypoint.</summary>
    public int PathIndex { get; set; }

    /// <summary>Last known position of the chase target (for investigating after losing sight).</summary>
    public (float X, float Y)? LastKnownTargetPos { get; set; }

    /// <summary>
    /// Set to true when the monster takes damage. Checked by CombatRecovery
    /// to interrupt retreat and re-engage the attacker immediately.
    /// </summary>
    public bool WasRecentlyHit { get; set; }

    // ── Overrides ───────────────────────────────────────────────────
    public override bool IsTargetable => State == MonsterState.Alive && Health > 0f;

    public override double ApplyDamage(double amount)
    {
        if (State != MonsterState.Alive || amount <= 0)
            return 0;

        var before = Health;
        var dealt = (float)Math.Min(amount, before);
        Health = before - dealt;

        // Flag for CombatRecovery to detect incoming damage and re-engage
        WasRecentlyHit = true;

        if (Health <= 0f)
        {
            Health = 0f;
            State = MonsterState.Dead;
            IsActive = false;
            TimeSinceDeath = 0f;
        }

        return dealt;
    }
}

using System;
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
/// </summary>
public enum AiBehavior
{
    /// <summary>Wandering randomly or standing idle — no threat detected.</summary>
    Idle,

    /// <summary>Investigating a noise or last-known position.</summary>
    Investigating,

    /// <summary>Actively chasing and attacking a target.</summary>
    Aggressive,

    /// <summary>Running away from a threat.</summary>
    Fleeing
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

    /// <summary>World Y position in tiles (fractional).</summary>
    public float Y { get; set; }

    /// <summary>Dungeon depth level index where this monster resides.</summary>
    public int DepthLevel { get; set; }

    // ── State / AI ──────────────────────────────────────────────────
    public MonsterState State { get; set; } = MonsterState.Alive;
    public AiBehavior Behavior { get; set; } = AiBehavior.Idle;
    public SimulationTier Tier { get; set; } = SimulationTier.Dormant;

    /// <summary>Cooldown timer remaining before the monster can attack again (seconds).</summary>
    public float AttackCooldownRemaining { get; set; }

    /// <summary>Remaining time for the visual weapon swing animation (seconds).</summary>
    public float SwingTimer { get; set; }

    /// <summary>Total duration of the current swing animation (seconds).</summary>
    public float SwingDuration { get; set; }

    /// <summary>Time since death in seconds (used for corpse fade / cleanup).</summary>
    public float TimeSinceDeath { get; set; }

    // ── Pathfinding ─────────────────────────────────────────────────
    /// <summary>Current path the monster is following (tile coordinates).</summary>
    public (int X, int Y)[]? CurrentPath { get; set; }

    /// <summary>Index into <see cref="CurrentPath"/> for the next waypoint.</summary>
    public int PathIndex { get; set; }

    /// <summary>Last known position of the chase target (for investigating after losing sight).</summary>
    public (float X, float Y)? LastKnownTargetPos { get; set; }

    // ── Overrides ───────────────────────────────────────────────────
    public override bool IsTargetable => State == MonsterState.Alive && Health > 0f;

    public override double ApplyDamage(double amount)
    {
        if (State != MonsterState.Alive || amount <= 0)
            return 0;

        var before = Health;
        var dealt = (float)Math.Min(amount, before);
        Health = before - dealt;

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

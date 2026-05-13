using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Read/write contract exposing the creature stats, resources, and identity
/// that the Items/crafting/combat systems need.  Implemented by
/// <see cref="CreatureEntity"/> (primary) and <see cref="MinimalCreatureStats"/>
/// (lightweight adapter for serialization and combat calculations).
/// </summary>
public interface ICreatureStats
{
    // ── Identity ────────────────────────────────────────────────
    EntityId CharacterId { get; }

    // ── Carry / encumbrance ─────────────────────────────────────
    double CurrentCarryMass { get; set; }
    double MaxCarryMass { get; set; }

    // ── Lifeforce (magical energy) ──────────────────────────────
    double LifeforceCurrent { get; set; }
    double LifeforceMax { get; set; }
    double LifeforceRegenPerSecond { get; set; }

    // ── Stamina ─────────────────────────────────────────────────
    double StaminaCurrent { get; set; }
    double StaminaMax { get; set; }
    double StaminaRegenPerSecond { get; set; }

    /// <summary>
    /// Accumulated fatigue debt from over-exertion in the Spent zone.
    /// Reduces regen rate by up to 50%. Decays automatically during rest.
    /// </summary>
    double ExhaustionDebt { get; set; }

    /// <summary>
    /// Whether the Second Wind burst has already fired this exhaustion cycle.
    /// Reset to false when stamina reaches maximum.
    /// </summary>
    bool SecondWindUsed { get; set; }

    // ── Essence ─────────────────────────────────────────────────
    double Essence { get; set; }

    // ── Stats ───────────────────────────────────────────────────
    double Strength { get; set; }
    double Dexterity { get; set; }
    double Intelligence { get; set; }
    double CraftingSkill { get; set; }

    /// <summary>
    /// Name-keyed stat dictionary for legacy/serialization consumers.
    /// </summary>
    Dictionary<string, double> Stats { get; }

    // ── Blood modifiers ─────────────────────────────────────────
    /// <summary>
    /// Strength multiplier derived from blood ratio (1.0 = full blood).
    /// Defaults to 1.0 for implementations without a blood system.
    /// </summary>
    double BloodStrengthMultiplier => 1.0;
}

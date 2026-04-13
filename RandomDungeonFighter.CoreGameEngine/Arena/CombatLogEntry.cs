using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>
/// A single combat hit captured during an arena fight.
/// Snapshots all <see cref="Combat.Pipeline.DamageReport"/> fields plus
/// attacker/defender identity so the pooled report can be safely recycled.
/// </summary>
public sealed class CombatLogEntry
{
    /// <summary>Seconds elapsed since the fight started.</summary>
    public double TimestampSeconds { get; set; }

    // ── Attacker ────────────────────────────────────────────────────
    public string AttackerId { get; set; } = string.Empty;
    public string AttackerName { get; set; } = string.Empty;

    // ── Defender ────────────────────────────────────────────────────
    public string DefenderId { get; set; } = string.Empty;
    public string DefenderName { get; set; } = string.Empty;

    // ── Hit Location ────────────────────────────────────────────────
    public string HitBodyPartName { get; set; } = string.Empty;
    public string HitBodyPartType { get; set; } = string.Empty;

    // ── Damage ──────────────────────────────────────────────────────
    public double DamageAfterArmour { get; set; }

    // ── Wound ───────────────────────────────────────────────────────
    public string WoundSeverity { get; set; } = string.Empty;
    public string PenetrationDepth { get; set; } = string.Empty;

    // ── Organs ──────────────────────────────────────────────────────
    public List<string> OrgansHit { get; set; } = new();

    // ── Injuries ────────────────────────────────────────────────────
    public List<CombatLogInjuryEffect> InjuryEffects { get; set; } = new();

    // ── Armour Breaks ───────────────────────────────────────────────
    public List<string> ArmourPartsDestroyed { get; set; } = new();

    // ── Critical / Lethal ───────────────────────────────────────────
    public bool IsLethal { get; set; }
    public List<CombatLogDeathTimer> DeathTimersStarted { get; set; } = new();

    // ── Bleed ───────────────────────────────────────────────────────
    public double BleedRateChange { get; set; }
}

/// <summary>
/// Snapshot of an <see cref="Combat.Injuries.InjuryEffect"/> for serialisation.
/// </summary>
public sealed class CombatLogInjuryEffect
{
    public string AffectedStat { get; set; } = string.Empty;
    public double Multiplier { get; set; }
    public string? SpecialEffect { get; set; }
    public string SourcePartType { get; set; } = string.Empty;
    public string TriggeringSeverity { get; set; } = string.Empty;
}

/// <summary>
/// Snapshot of a death timer started by a critical injury.
/// </summary>
public sealed class CombatLogDeathTimer
{
    public string OrganName { get; set; } = string.Empty;
    public double RemainingSeconds { get; set; }
}

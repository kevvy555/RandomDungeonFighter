using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

/// <summary>
/// Aggregated stat multipliers produced by <see cref="InjuryEffectService.ComputeEffects"/>.
/// All values are multiplicative: 1.0 = no penalty, 0.5 = 50% reduction.
/// Applied by game systems (AI, movement, combat) to derive effective creature stats.
/// </summary>
public sealed class StatModifierSet
{
    /// <summary>Movement speed multiplier (leg injuries reduce this).</summary>
    public double SpeedMultiplier { get; set; } = 1.0;

    /// <summary>Strength multiplier (arm/torso injuries reduce this).</summary>
    public double StrengthMultiplier { get; set; } = 1.0;

    /// <summary>Attack accuracy multiplier (eye, hand injuries reduce this).</summary>
    public double AccuracyMultiplier { get; set; } = 1.0;

    /// <summary>Situational awareness multiplier (head, ear, eye injuries reduce this).</summary>
    public double AwarenessMultiplier { get; set; } = 1.0;

    /// <summary>Attack speed multiplier (arm/hand injuries reduce this).</summary>
    public double AttackSpeedMultiplier { get; set; } = 1.0;

    /// <summary>
    /// Any special effects triggered by injury state across all body parts.
    /// E.g. "DropHeldItem", "CannotWalk".
    /// </summary>
    public List<string> SpecialEffects { get; } = new();

    /// <summary>True if any stat is less than 1.0 or any special effects are present.</summary>
    public bool HasPenalty =>
        SpeedMultiplier < 1.0 ||
        StrengthMultiplier < 1.0 ||
        AccuracyMultiplier < 1.0 ||
        AwarenessMultiplier < 1.0 ||
        AttackSpeedMultiplier < 1.0 ||
        SpecialEffects.Count > 0;

    /// <summary>
    /// Returns a <see cref="StatModifierSet"/> with all multipliers at 1.0 (no penalties).
    /// </summary>
    public static StatModifierSet None => new();

    /// <summary>
    /// Applies a single stat multiplier by name.
    /// Multiplies the current value, so cumulative effects compound.
    /// </summary>
    public void ApplyStat(string statName, double multiplier)
    {
        switch (statName)
        {
            case "Speed":        SpeedMultiplier       *= multiplier; break;
            case "Strength":     StrengthMultiplier    *= multiplier; break;
            case "Accuracy":     AccuracyMultiplier    *= multiplier; break;
            case "Awareness":    AwarenessMultiplier   *= multiplier; break;
            case "AttackSpeed":  AttackSpeedMultiplier *= multiplier; break;
        }
    }
}

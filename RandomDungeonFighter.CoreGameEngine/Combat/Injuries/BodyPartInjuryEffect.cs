using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

/// <summary>
/// Defines a single injury rule for a specific body part type.
/// Part of an <see cref="InjuryEffectDefinition"/> species entry.
/// </summary>
public sealed class BodyPartInjuryEffect
{
    /// <summary>Which body part type this rule applies to.</summary>
    public BodyPartType PartType { get; set; }

    /// <summary>Minimum wound severity required to trigger this effect.</summary>
    public WoundSeverity MinSeverity { get; set; }

    /// <summary>
    /// Which stat is modified (e.g. "Speed", "Strength", "Accuracy",
    /// "Awareness", "AttackSpeed").
    /// </summary>
    public string AffectedStat { get; set; } = string.Empty;

    /// <summary>
    /// Stat multiplier (e.g. 0.7 = 30% penalty, 1.0 = no change).
    /// Cumulative effects are multiplied together when both legs are injured.
    /// </summary>
    public double Multiplier { get; set; } = 1.0;

    /// <summary>
    /// Whether this effect stacks with the same stat on other injured parts of the same type.
    /// True = both injured legs combine for a worse penalty.
    /// </summary>
    public bool Cumulative { get; set; }

    /// <summary>
    /// Optional special effect string.
    /// Examples: "DropHeldItem", "CannotWalk". Do not encode lethal organ timing here;
    /// vital-organ survival is defined on species organ definitions (OrganDefinition).
    /// Null for stat-only effects.
    /// </summary>
    public string? SpecialEffect { get; set; }
}

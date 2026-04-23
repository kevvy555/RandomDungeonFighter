namespace RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

/// <summary>
/// An active injury effect currently applied to a creature.
/// Produced by <see cref="InjuryEffectService.ComputeEffects"/> and consumed
/// by the combat pipeline's InjuryEffectStep.
/// </summary>
public sealed class InjuryEffect : IInjurySpecialEffectView
{
    /// <summary>
    /// The stat being modified (e.g. "Speed", "Strength", "Accuracy", "Awareness", "AttackSpeed").
    /// </summary>
    public string AffectedStat { get; set; } = string.Empty;

    /// <summary>
    /// Multiplier applied to the stat (e.g. 0.7 = 30% reduction, 1.0 = no effect).
    /// </summary>
    public double Multiplier { get; set; } = 1.0;

    /// <summary>
    /// Optional special effect triggered by this injury
    /// (e.g. "DropHeldItem", "CannotWalk"). Lethal organ rules live on species organ data.
    /// Null for stat-only effects.
    /// </summary>
    public string? SpecialEffect { get; set; }

    /// <summary>Source body part type that caused this effect.</summary>
    public Physical.Components.BodyPartType SourcePartType { get; set; }

    /// <summary>Wound severity that triggered this effect.</summary>
    public Physical.Components.WoundSeverity TriggeringSeverity { get; set; }
}

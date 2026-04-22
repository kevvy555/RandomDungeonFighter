using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

/// <summary>
/// Data-driven per-species injury effect definition.
/// Loaded from JSON by <see cref="InjuryEffectService"/> at startup.
/// Maps body part wounds to stat penalties and special effects.
/// </summary>
public sealed class InjuryEffectDefinition
{
    /// <summary>
    /// Species identifier this definition applies to.
    /// Use "generic" for a fallback that applies to all unlisted species.
    /// </summary>
    public string SpeciesId { get; set; } = string.Empty;

    /// <summary>
    /// All per-body-part injury rules for this species.
    /// Multiple entries can exist for the same body part (e.g. both Strength and Speed
    /// penalties on an arm wound).
    /// </summary>
    public List<BodyPartInjuryEffect> Effects { get; set; } = new();
}

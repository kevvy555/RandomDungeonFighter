namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Value object identifying an environmental damage source.
/// Separate from <see cref="CombatSource"/> — environmental deaths have no attacker entity,
/// no XP attribution, and no retaliation target.
/// </summary>
public sealed class EnvironmentalSource
{
    /// <summary>
    /// Type name of the environmental damage (e.g. "Lava", "Fall", "Poison", "Drowning").
    /// Used for death log and cause-of-death persistence.
    /// </summary>
    public string DamageTypeName { get; init; } = string.Empty;

    /// <summary>
    /// Optional description of the specific source (e.g. "the pit trap on level 3").
    /// Null when not applicable.
    /// </summary>
    public string? SourceDescription { get; init; }
}

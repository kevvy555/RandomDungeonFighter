using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Defines an internal organ carried by a species.
/// Each entry describes the organ type, how many the species has,
/// which external body part contains it, and its vital characteristics.
/// </summary>
public sealed class OrganDefinition
{
    /// <summary>The anatomical type of the organ (e.g. Heart, Brain, Lung).</summary>
    public BodyPartType OrganType { get; set; }

    /// <summary>Number of this organ the species possesses (e.g. 2 lungs, 1 brain).</summary>
    public int Count { get; set; } = 1;

    /// <summary>Which external body part contains this organ (e.g. Torso for Heart).</summary>
    public BodyPartType ContainedIn { get; set; }

    /// <summary>Whether destruction of this organ can cause death.</summary>
    public bool IsVital { get; set; }

    /// <summary>
    /// Seconds until death after this organ is destroyed.
    /// Null means instant death. E.g. 5.0 for a heart (bleed-out timer).
    /// </summary>
    public double? DeathTimerSeconds { get; set; }

    /// <summary>
    /// Optional special ability identifier granted by this organ.
    /// Null for standard organs. Extensible for monster-specific abilities.
    /// </summary>
    public string? SpecialAbilityId { get; set; }
}

using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Per-weapon-type penetration and damage modifiers for wound-depth calculations.
/// Data-driven -- values are configured per weapon type, not hard-coded.
/// <para>
/// Positive <see cref="PenetrationModifier"/> = easier to reach organs.
/// Negative = harder. <see cref="BoneDamageModifier"/> increases fracture/crush damage.
/// </para>
/// </summary>
public sealed class WeaponPenetrationConfig
{
    /// <summary>The weapon type this configuration applies to.</summary>
    public WeaponType WeaponType { get; init; }

    /// <summary>
    /// Depth modifier applied to tissue penetration calculations.
    /// Positive = deeper penetration (piercing), negative = shallower (slashing).
    /// </summary>
    public float PenetrationModifier { get; init; }

    /// <summary>
    /// Bone damage multiplier. Higher values increase fracture chance and crush damage.
    /// Blunt weapons typically have the highest bonus.
    /// </summary>
    public float BoneDamageModifier { get; init; }

    /// <summary>Default penetration configurations for standard weapon types.</summary>
    public static IReadOnlyDictionary<WeaponType, WeaponPenetrationConfig> Defaults { get; } =
        new Dictionary<WeaponType, WeaponPenetrationConfig>
        {
            [WeaponType.Piercing] = new()
            {
                WeaponType = WeaponType.Piercing,
                PenetrationModifier = 0.6f,
                BoneDamageModifier = 0.3f,
            },
            [WeaponType.Slashing] = new()
            {
                WeaponType = WeaponType.Slashing,
                PenetrationModifier = -0.2f,
                BoneDamageModifier = 0.5f,
            },
            [WeaponType.Blunt] = new()
            {
                WeaponType = WeaponType.Blunt,
                PenetrationModifier = -0.4f,
                BoneDamageModifier = 1.2f,
            },
        };
}

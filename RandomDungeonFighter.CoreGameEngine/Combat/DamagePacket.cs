using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Input value object for <see cref="IDamageable.ApplyDamage(DamagePacket)"/>.
/// Carries the raw damage and contextual information needed by the target to resolve impact.
/// <para>
/// Minimal in Phase 1; expanded with weapon type, penetration modifiers, and attack metadata
/// when the 9-step damage pipeline is implemented in Phase 7.
/// </para>
/// </summary>
public sealed class DamagePacket
{
    /// <summary>Identifier of the entity dealing damage.</summary>
    public EntityId AttackerId { get; init; }

    /// <summary>Raw damage value before target-side reduction.</summary>
    public double RawDamage { get; init; }

    /// <summary>Strike intensity / force of the attack.</summary>
    public double StrikeIntensity { get; init; }

    /// <summary>Surface hardness of the weapon used (for weapon-on-armour wear calculations).</summary>
    public double WeaponSurfaceHardness { get; init; }

    /// <summary>
    /// Weapon damage type for penetration and wound-depth calculations.
    /// Defaults to <see cref="WeaponType.Blunt"/> (unarmed / environmental).
    /// </summary>
    public WeaponType WeaponType { get; init; } = WeaponType.Blunt;

    /// <summary>Weapon mass in kilograms (armour wear).</summary>
    public double WeaponMass { get; init; }

    /// <summary>Striking contact volume in cubic metres (armour wear).</summary>
    public double WeaponContactVolume { get; init; }
}

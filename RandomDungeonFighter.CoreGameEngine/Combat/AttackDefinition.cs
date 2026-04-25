namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Describes the parameters of a single attack for damage pipeline resolution.
/// Used by <see cref="CombatTarget"/> to carry attack data into the pipeline.
/// Spell attacks use this same type with the spell's damage values.
/// </summary>
public sealed class AttackDefinition
{
    /// <summary>Raw damage output of the attack before target-side reduction.</summary>
    public double RawDamage { get; init; }

    /// <summary>Strike intensity / force of the attack.</summary>
    public double StrikeIntensity { get; init; }

    /// <summary>Surface hardness of the weapon used.</summary>
    public double WeaponSurfaceHardness { get; init; }

    /// <summary>Weapon damage type for penetration calculations.</summary>
    public WeaponType WeaponType { get; init; } = WeaponType.Blunt;

    /// <summary>Weapon mass in kilograms (for armour wear).</summary>
    public double WeaponMass { get; init; }

    /// <summary>Striking contact volume in cubic metres (for armour wear).</summary>
    public double WeaponContactVolume { get; init; }

    /// <summary>
    /// Converts this attack definition into a <see cref="DamagePacket"/>
    /// with the specified attacker ID.
    /// </summary>
    public DamagePacket ToDamagePacket(Items.Common.EntityId attackerId) => new()
    {
        AttackerId = attackerId,
        RawDamage = RawDamage,
        StrikeIntensity = StrikeIntensity,
        WeaponSurfaceHardness = WeaponSurfaceHardness,
        WeaponType = WeaponType,
        WeaponMass = WeaponMass,
        WeaponContactVolume = WeaponContactVolume
    };
}

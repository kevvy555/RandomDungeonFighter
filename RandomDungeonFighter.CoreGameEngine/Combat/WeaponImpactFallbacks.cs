using System;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Safe fallbacks for weapon mass (kg) and striking contact volume (m³) when item data is missing.
/// </summary>
public static class WeaponImpactFallbacks
{
    public const double DefaultWeaponMassKg = 1.0;
    public const double DefaultContactVolumeM3 = 0.0002;

    public static double MassKgForWeaponType(WeaponType weaponType) => weaponType switch
    {
        WeaponType.Piercing => 0.35,
        WeaponType.Slashing => 1.2,
        WeaponType.Blunt => 2.5,
        _ => DefaultWeaponMassKg
    };

    public static double ContactVolumeM3ForWeaponType(WeaponType weaponType) => weaponType switch
    {
        WeaponType.Piercing => 0.00005,
        WeaponType.Slashing => 0.00015,
        WeaponType.Blunt => 0.00035,
        _ => DefaultContactVolumeM3
    };

    /// <summary>Unarmed / natural strikes: medium mass, large contact area.</summary>
    public static double UnarmedMassKg => 0.6;

    public static double UnarmedContactVolumeM3 => 0.0004;

    public static double ClampWeaponMass(double massKg) => Math.Max(massKg, 0.25);

    public static double ClampContactVolume(double volumeM3) => Math.Max(volumeM3, 1e-9);
}

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Categorises weapon damage types for penetration and wound-depth calculations.
/// Each type applies different modifiers to tissue depth resolution and organ targeting.
/// </summary>
public enum WeaponType
{
    /// <summary>
    /// Piercing weapons (spear, arrow, dagger thrust).
    /// High depth modifier -- easier to reach deep tissues and organs.
    /// </summary>
    Piercing = 0,

    /// <summary>
    /// Slashing weapons (sword, axe edge).
    /// Moderate depth modifier -- harder to reach deep compared to piercing.
    /// Wide wound surface area.
    /// </summary>
    Slashing = 1,

    /// <summary>
    /// Blunt weapons (mace, hammer, fist).
    /// Low depth modifier but high bone damage bonus.
    /// Causes fractures and internal trauma.
    /// </summary>
    Blunt = 2,
}

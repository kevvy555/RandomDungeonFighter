namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Combat tuning data for a species — attack timing, vision, and loot.
/// <para>
/// <c>BaseDamage</c> is deprecated (W11) — all damage now flows through the weapon
/// system via <see cref="Combat.CombatAttackBuilder"/>. The field is retained for
/// backward compatibility with existing save data and species definitions.
/// </para>
/// </summary>
public sealed record SpeciesCombatProfile(
    /// <summary>Unique species identifier — must match the owning <see cref="SpeciesDefinition.SpeciesId"/>.</summary>
    string SpeciesId,

    /// <summary>
    /// [Deprecated W11] Legacy base melee damage. Retained for backward compatibility.
    /// New damage flows through weapon system. Defaults to 0.
    /// </summary>
    double BaseDamage,

    /// <summary>Seconds between melee attacks.</summary>
    float AttackCooldown,

    /// <summary>Melee reach in tiles (centre-to-centre). Used as fallback when no weapon equipped.</summary>
    float AttackRange,

    /// <summary>How far the species can see (in tiles).</summary>
    float VisionRange,

    /// <summary>Forward vision arc in degrees (total cone angle).</summary>
    float VisionArcDegrees,

    /// <summary>Material ID dropped as loot when this species dies (e.g. "mat_meat").</summary>
    string LootMaterialId,

    /// <summary>Number of loot items dropped on death.</summary>
    int LootCount);

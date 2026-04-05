namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Combat tuning data for a species — damage, attack timing, vision, and loot.
/// </summary>
public sealed record SpeciesCombatProfile(
    /// <summary>Unique species identifier — must match the owning <see cref="SpeciesDefinition.SpeciesId"/>.</summary>
    string SpeciesId,

    /// <summary>Base melee damage dealt per hit.</summary>
    double BaseDamage,

    /// <summary>Seconds between melee attacks.</summary>
    float AttackCooldown,

    /// <summary>Melee reach in tiles (centre-to-centre).</summary>
    float AttackRange,

    /// <summary>How far the species can see (in tiles).</summary>
    float VisionRange,

    /// <summary>Forward vision arc in degrees (total cone angle).</summary>
    float VisionArcDegrees,

    /// <summary>Material ID dropped as loot when this species dies (e.g. "mat_meat").</summary>
    string LootMaterialId,

    /// <summary>Number of loot items dropped on death.</summary>
    int LootCount);

using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>
/// How the seed behaves across consecutive arena fights.
/// </summary>
public enum ArenaSeedMode
{
    /// <summary>Same seed every fight — exact replay.</summary>
    Reuse,

    /// <summary>Seed increments by 1 each fight — same config, different RNG.</summary>
    Increment
}

/// <summary>
/// Whether the monster weapon is randomly generated or explicitly chosen.
/// </summary>
public enum ArenaWeaponMode
{
    /// <summary>Weapon parts and material chosen randomly by the generator.</summary>
    Random,

    /// <summary>Weapon parts and material are specified explicitly.</summary>
    Specific
}

/// <summary>
/// Complete configuration for an arena fight — player setup, monster setup,
/// room parameters, and seed control. Passed from <c>ArenaSetupScene</c> to
/// <c>DungeonGameScene</c> in arena mode.
/// </summary>
public sealed record ArenaConfig(
    // ── Fight Settings ──────────────────────────────────────────────
    int Seed = 0,
    ArenaSeedMode SeedMode = ArenaSeedMode.Reuse,
    int RoomSize = 20,

    // ── Player Setup ────────────────────────────────────────────────
    string PlayerSpeciesId = "human",
    double PlayerStrength = 10.0,
    double PlayerDexterity = 10.0,
    double PlayerMaxBloodVolume = 0.0,
    double PlayerStaminaMax = 100.0,
    string PlayerWeaponArchetype = "Short Sword",
    string PlayerWeaponMaterial = "mat_iron",
    ArenaArmourConfig? PlayerArmour = null,

    // ── Monster Setup ───────────────────────────────────────────────
    string MonsterSpeciesId = "orc",
    MonsterTier MonsterTier = MonsterTier.Normal,
    float MonsterSpeed = 3f,
    int MonsterCount = 3,
    double MonsterStrength = 10.0,
    double MonsterDexterity = 10.0,
    double MonsterMaxBloodVolume = 0.0,
    double MonsterStaminaMax = 100.0,
    float MonsterHealthRegen = 1f,
    ArenaWeaponMode MonsterWeaponMode = ArenaWeaponMode.Random,
    string MonsterWeaponArchetype = "Short Sword",
    string MonsterWeaponMaterial = "mat_iron",
    ArenaArmourConfig? MonsterArmour = null
);

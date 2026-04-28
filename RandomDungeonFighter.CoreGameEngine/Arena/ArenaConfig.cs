using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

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
/// Complete configuration for an arena fight — player loadout, monster setup,
/// room parameters, seed control, and optional roster character binding.
/// </summary>
public sealed record ArenaConfig(
    // ── Fight Settings ──────────────────────────────────────────────
    int Seed = 0,
    ArenaSeedMode SeedMode = ArenaSeedMode.Reuse,
    int RoomSize = 20,

    // ── Player Setup ────────────────────────────────────────────────
    /// <summary>When null, defaults to a standard human short-sword loadout.</summary>
    PlayerLoadoutBlueprint? PlayerLoadout = null,
    /// <summary>When set, the fight uses this persisted character instead of a temporary arena fighter.</summary>
    EntityId? PlayerRosterCharacterId = null,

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
    ArenaArmourConfig? MonsterArmour = null);

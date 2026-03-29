namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>
/// Simulation tier determines how much CPU is spent on a monster
/// based on its distance from the player.
/// </summary>
public enum SimulationTier
{
    /// <summary>Full AI, animation, pathfinding — monster is near the player.</summary>
    Full,

    /// <summary>Simplified AI with less frequent updates — monster is in nearby rooms.</summary>
    Reduced,

    /// <summary>Minimal bookkeeping only — monster is far away or off-screen.</summary>
    Dormant
}

/// <summary>
/// Data-driven species definition for a monster type.
/// Each species gets one <see cref="MonsterConfig"/> instance; individual monsters
/// reference it by <see cref="SpeciesId"/>.
/// </summary>
public sealed record MonsterConfig(
    /// <summary>Unique species identifier (e.g. "orc").</summary>
    string SpeciesId,

    /// <summary>Display name shown in HUD / floating text.</summary>
    string DisplayName,

    // ── Health ──────────────────────────────────────────────────────
    /// <summary>Base maximum health for this species.</summary>
    double BaseHealth,

    /// <summary>Health regeneration per second (0 = no regen).</summary>
    float HealthRegenPerSecond = 0f,

    // ── Movement ────────────────────────────────────────────────────
    /// <summary>Movement speed in tiles per second.</summary>
    float SpeedTilesPerSecond = 3f,

    // ── Combat ──────────────────────────────────────────────────────
    /// <summary>Base melee damage dealt per hit.</summary>
    double BaseDamage = 10.0,

    /// <summary>Seconds between melee attacks.</summary>
    float AttackCooldown = 1.0f,

    /// <summary>Melee reach in tiles (centre-to-centre).</summary>
    float AttackRange = 1.5f,

    // ── Vision / Perception ─────────────────────────────────────────
    /// <summary>How far the monster can see (in tiles).</summary>
    float VisionRange = 20f,

    /// <summary>Forward vision arc in degrees (total cone angle).</summary>
    float VisionArcDegrees = 120f,

    // ── Body material ───────────────────────────────────────────────
    /// <summary>Material ID used for surface hardness when the monster is hit.</summary>
    string BodyMaterialId = "mat_flesh",

    // ── Loot ────────────────────────────────────────────────────────
    /// <summary>Material ID dropped as meat when the monster dies.</summary>
    string LootMaterialId = "mat_meat",

    /// <summary>Number of meat items dropped on death.</summary>
    int LootCount = 1,

    // ── Spawn ───────────────────────────────────────────────────────
    /// <summary>Minimum dungeon depth level at which this species can spawn.</summary>
    int MinDepthLevel = 0,

    /// <summary>Maximum number of this species alive per dungeon level at once.</summary>
    int MaxPerLevel = 20,

    /// <summary>Base probability (0-1) of spawning when a spawn check triggers.</summary>
    float SpawnChance = 0.9f,

    // ── Stat scaling ────────────────────────────────────────────────
    /// <summary>Minimum base stat value at depth 0 (spec 2.5.1: 1-5 range).</summary>
    int BaseStatMin = 1,

    /// <summary>Maximum base stat value at depth 0.</summary>
    int BaseStatMax = 5,

    /// <summary>Additional stat points per dungeon depth level (configurable, kept gentle).</summary>
    float StatScalePerLevel = 0.5f,

    // ── Stamina ─────────────────────────────────────────────────────
    /// <summary>Base maximum stamina for this species.</summary>
    double BaseStamina = 100.0,

    /// <summary>Base stamina regeneration per second.</summary>
    double StaminaRegenPerSecond = 5.0,

    // ── Sprites ─────────────────────────────────────────────────────
    /// <summary>Content path prefix for living body-part sprites (e.g. "Sprites/Orc").</summary>
    string SpritePrefix = "Sprites/Orc",

    /// <summary>Content path for the single dead/corpse sprite.</summary>
    string DeadSpritePath = "Sprites/DeadOrc",

    // ── Collision ────────────────────────────────────────────────────
    /// <summary>Circle collision radius in tiles for entity-vs-entity collision.</summary>
    float CollisionRadius = 0.4f);

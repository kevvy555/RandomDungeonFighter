namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Spawn, stat-scaling, and species tuning data for a species.
/// Fully replaces the spawn/stat/movement/rendering sections of the former <c>MonsterConfig</c>.
/// </summary>
public sealed record SpeciesSpawnProfile(
    /// <summary>Unique species identifier — must match the owning <see cref="SpeciesDefinition.SpeciesId"/>.</summary>
    string SpeciesId,

    /// <summary>Minimum dungeon depth level at which this species can spawn.</summary>
    int MinDepthLevel,

    /// <summary>Maximum number of this species alive per dungeon level at once.</summary>
    int MaxPerLevel,

    /// <summary>Base probability (0–1) of spawning when a spawn check triggers.</summary>
    float SpawnChance,

    /// <summary>Minimum base stat value at depth 0.</summary>
    int BaseStatMin,

    /// <summary>Maximum base stat value at depth 0.</summary>
    int BaseStatMax,

    /// <summary>Additional stat points granted per dungeon depth level.</summary>
    float StatScalePerLevel,

    /// <summary>Base maximum stamina for this species.</summary>
    double BaseStamina,

    /// <summary>Base stamina regeneration per second.</summary>
    double StaminaRegenPerSecond,

    // ── Health ──────────────────────────────────────────────────────
    /// <summary>Base maximum health for this species.</summary>
    double BaseHealth = 80.0,

    /// <summary>Health regeneration per second (0 = no regen).</summary>
    float HealthRegenPerSecond = 0f,

    // ── Movement ────────────────────────────────────────────────────
    /// <summary>Movement speed in tiles per second.</summary>
    float SpeedTilesPerSecond = 3f,

    // ── Sprites ─────────────────────────────────────────────────────
    /// <summary>Content path prefix for legacy composite sprites (e.g. "Images/Creatures/Orc/Limbs/Orc" maps to OrcHeadAndShoulders).</summary>
    string SpritePrefix = "",

    /// <summary>Content path for the single dead/corpse sprite.</summary>
    string DeadSpritePath = "",

    // ── Collision ────────────────────────────────────────────────────
    /// <summary>Circle collision radius in tiles for entity-vs-entity collision.</summary>
    float CollisionRadius = 0.4f);

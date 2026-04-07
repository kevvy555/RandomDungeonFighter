using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>
/// Kind discriminator for world entities (spec 2.17.5).
/// </summary>
public enum WorldEntityKind
{
    Corpse,
    DroppedItem
}

/// <summary>
/// A persistent blood splatter left on the floor at the site of a combat hit.
/// Rendered as procedural pixels coloured by <see cref="BloodColorPacked"/> and fades out over its lifetime.
/// </summary>
public sealed class BloodSplatter
{
    /// <summary>Absolute world X position (tiles).</summary>
    public float X { get; init; }

    /// <summary>Absolute world Y position (tiles).</summary>
    public float Y { get; init; }

    /// <summary>Dungeon depth level where the splatter exists.</summary>
    public int DepthLevel { get; init; }

    /// <summary>Dungeon index where the splatter exists (for multi-dungeon isolation).</summary>
    public int DungeonIndex { get; init; }

    /// <summary>Number of blood pixels to draw (scales with hit severity).</summary>
    public int SplatCount { get; init; } = 8;

    /// <summary>Deterministic seed for procedural pixel placement.</summary>
    public int Seed { get; init; }

    /// <summary>Time remaining before the splatter fades out completely (seconds).</summary>
    public float TimeRemaining { get; set; } = 8f;

    /// <summary>Total lifetime at creation (for computing fade alpha).</summary>
    public float TotalLifetime { get; init; } = 8f;

    /// <summary>
    /// Packed RGBA blood colour (0xRRGGBBAA). Default red (0xFF0000FF).
    /// Allows species-specific blood colours (e.g. green for orcs).
    /// </summary>
    public uint BloodColorPacked { get; init; } = 0xFF0000FF;
}

/// <summary>
/// A corpse left behind when a monster dies. Displayed as a single dead sprite.
/// Can be hit/destroyed to yield meat loot. Persists forever (spec 2.18).
/// Supports stacking: up to 3 high, 2-3 high blocks LOS and pathfinding (spec 2.17.1-3).
/// Extends <see cref="WorldEntity"/> so it participates in the standard world-object
/// hierarchy (X, Y, Z, Rotation, Scale, IsVisible, etc.) and implements
/// <see cref="IDamageable"/> for combat interaction.
/// </summary>
public sealed class CorpseEntity : WorldEntity, IDamageable
{
    /// <summary>Dungeon depth level index (convenience alias for the integer part of Z).</summary>
    public int DepthLevel
    {
        get => (int)Z;
        set => Z = value;
    }

    /// <summary>Dungeon index where this corpse exists (for multi-dungeon isolation).</summary>
    public int DungeonIndex { get; set; }

    /// <summary>Species ID of the monster this corpse came from (used for sprite lookup).</summary>
    public string SpeciesId { get; init; } = "";

    /// <summary>Content path to the dead sprite texture.</summary>
    public string DeadSpritePath { get; init; } = "";

    /// <summary>Material ID for loot dropped when the corpse is destroyed.</summary>
    public string LootMaterialId { get; init; } = "mat_meat";

    /// <summary>Number of loot items to drop when destroyed.</summary>
    public int LootCount { get; init; } = 1;

    /// <summary>Facing angle at time of death (for rendering).</summary>
    public float FacingAngle
    {
        get => Rotation;
        set => Rotation = value;
    }

    /// <summary>Time in seconds since the corpse was created.</summary>
    public float Age { get; set; }

    /// <summary>Maximum time the corpse persists (float.MaxValue = forever per spec 2.18).</summary>
    public float MaxAge { get; set; } = float.MaxValue;

    /// <summary>Corpse-specific health (separate from GameEntity.Health for double precision).</summary>
    public double CorpseHealth { get; set; } = 50.0;

    /// <summary>Maximum corpse health.</summary>
    public double MaxCorpseHealth { get; set; } = 50.0;

    /// <summary>Stack height at this tile position (1 = single corpse, 2-3 = stack). Updated by MonsterService.</summary>
    public int StackHeight { get; set; } = 1;

    /// <summary>Number of hits this corpse has received (for visual blood marks, spec 2.17.4).</summary>
    public int HitCount { get; set; }

    /// <summary>
    /// Packed RGBA blood colour inherited from the living monster.
    /// Used for blood splatters when the corpse is struck.
    /// </summary>
    public uint BloodColorPacked { get; init; } = 0xFF0000FF;

    /// <summary>
    /// Item IDs carried by this corpse (transferred from the monster on death).
    /// The player can loot all items by right-clicking the corpse.
    /// </summary>
    public List<EntityId> CarriedItemIds { get; set; } = [];

    /// <summary>
    /// Resource chunks carried by this corpse (e.g. boss ingot rewards).
    /// The player can loot all chunks by right-clicking the corpse.
    /// If the corpse is destroyed, carried chunks spill onto the floor.
    /// </summary>
    public List<ResourceChunkEntity> CarriedChunks { get; set; } = [];

    public WorldEntityKind EntityKind => WorldEntityKind.Corpse;

    // ── IDamageable ─────────────────────────────────────────────────
    public EntityId DamageableId => Id;
    public double SurfaceHardness => 0.05; // Soft organic matter
    public double CurrentHealth => CorpseHealth;
    double IDamageable.MaxHealth => MaxCorpseHealth;
    public bool IsTargetable => IsActive;
    public DamageableKind Kind => DamageableKind.WorldEntity;

    public double ApplyDamage(double amount)
    {
        if (!IsActive || amount <= 0)
            return 0;

        var dealt = Math.Min(amount, CorpseHealth);
        CorpseHealth -= dealt;
        HitCount++;

        if (CorpseHealth <= 0)
        {
            CorpseHealth = 0;
            IsActive = false;
        }

        return dealt;
    }
}

/// <summary>
/// A weapon or item dropped on the ground when a monster dies (spec 2.18).
/// Exists as a separate world entity from the corpse.
/// </summary>
public sealed class DroppedItemEntity : WorldEntity
{
    /// <summary>Dungeon depth level index.</summary>
    public int DepthLevel
    {
        get => (int)Z;
        set => Z = value;
    }

    /// <summary>The item ID referencing the weapon in ItemStorageService.</summary>
    public EntityId ItemId { get; set; }

    /// <summary>Species of the monster that dropped this item.</summary>
    public string SourceSpeciesId { get; set; } = "";

    public WorldEntityKind EntityKind => WorldEntityKind.DroppedItem;
}

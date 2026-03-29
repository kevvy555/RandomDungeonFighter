using System;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>
/// A corpse left behind when a monster dies. Displayed as a single dead sprite.
/// Can be hit/destroyed to yield meat loot. Fades out over time if not interacted with.
/// Extends <see cref="WorldObjectBase"/> so it participates in the standard world-object
/// hierarchy (X, Y, Z, Rotation, Scale, IsVisible, etc.) and implements
/// <see cref="IDamageable"/> for combat interaction.
/// </summary>
public sealed class CorpseEntity : WorldObjectBase, IDamageable
{
    /// <summary>Dungeon depth level index (convenience alias for the integer part of Z).</summary>
    public int DepthLevel
    {
        get => (int)Z;
        set => Z = value;
    }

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

    /// <summary>Maximum time the corpse persists before auto-removal (seconds).</summary>
    public float MaxAge { get; set; } = 120f;

    /// <summary>Corpse-specific health (separate from GameEntity.Health for double precision).</summary>
    public double CorpseHealth { get; set; } = 50.0;

    /// <summary>Maximum corpse health.</summary>
    public double MaxCorpseHealth { get; set; } = 50.0;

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

        if (CorpseHealth <= 0)
        {
            CorpseHealth = 0;
            IsActive = false;
        }

        return dealt;
    }
}

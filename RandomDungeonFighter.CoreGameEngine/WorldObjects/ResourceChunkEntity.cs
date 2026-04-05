using System;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.WorldObjects;

/// <summary>
/// A physical resource chunk in the game world — spawned by mining, picked up into inventory,
/// consumed by crafting. Extends <see cref="WorldEntity"/> for spatial presence and implements
/// <see cref="IDamageable"/> so chunks can be smashed into smaller pieces.
/// <para>
/// Mass is derived from <see cref="Physical.PhysicalBase"/> (Density × Width × Height × Depth).
/// Replaces the abstract <c>MaterialStack</c> count-based model with physical mass-based resources.
/// </para>
/// </summary>
public class ResourceChunkEntity : WorldEntity, IDamageable
{
    /// <summary>
    /// Material purity on a 0.0–1.0 scale.
    /// Affects material properties and alloying behaviour when used in crafting.
    /// </summary>
    public double Purity { get; set; }

    /// <summary>
    /// Extraction yield factor (0.0–1.0).
    /// Represents how efficiently this chunk can be refined into usable material.
    /// </summary>
    public double Yield { get; set; }

    /// <summary>
    /// Surface hardness for combat resolution. Derived from material density as a proxy.
    /// </summary>
    public double ChunkSurfaceHardness { get; set; } = 10.0;

    public ResourceChunkEntity() { }

    public ResourceChunkEntity(
        DefinitionId materialId,
        double width,
        double height,
        double depth,
        double purity,
        double yield,
        Func<DefinitionId, double>? densityResolver = null)
    {
        MaterialId = materialId;
        base.Width = (float)width;
        base.Height = (float)height;
        base.Depth = (float)depth;
        Purity = purity;
        Yield = yield;
        DensityResolver = densityResolver;
    }

    // ── IDamageable ─────────────────────────────────────────────────
    EntityId IDamageable.DamageableId => Id;
    double IDamageable.SurfaceHardness => ChunkSurfaceHardness;
    double IDamageable.CurrentHealth => Health;
    double IDamageable.MaxHealth => MaxHealth;
    DamageableKind IDamageable.Kind => DamageableKind.WorldEntity;

    /// <summary>Whether this chunk can receive damage (not destroyed yet).</summary>
    public bool IsTargetable => IsActive && Health > 0f;

    /// <summary>
    /// Applies damage to this chunk. When health reaches zero, the chunk is destroyed.
    /// Smashing a chunk could produce smaller chunks (handled by caller).
    /// </summary>
    public double ApplyDamage(double amount)
    {
        if (!IsTargetable || amount <= 0.0) return 0.0;

        var before = Health;
        var dealt = (float)Math.Min(amount, before);
        Health = before - dealt;

        if (Health <= 0f)
        {
            Health = 0f;
            IsActive = false;
        }

        return dealt;
    }
}

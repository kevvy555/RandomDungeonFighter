using System;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Interfaces;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.WorldObjects;

/// <summary>
/// A physical resource chunk in the game world -- spawned by mining, picked up into inventory,
/// consumed by crafting. Extends <see cref="WorldEntity"/> for spatial presence and implements
/// <see cref="IDamageable"/> so chunks can be smashed into smaller pieces.
/// Also implements <see cref="IHoldable"/> (can be carried) and <see cref="IWorldPresence"/>
/// (has position in the world).
/// <para>
/// Mass is derived from <see cref="Physical.PhysicalBase"/> (Density x Width x Height x Depth).
/// Replaces the abstract <c>MaterialStack</c> count-based model with physical mass-based resources.
/// </para>
/// </summary>
public class ResourceChunkEntity : WorldEntity, IDamageable, IHoldable, IWorldPresence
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

    public Items.Processing.Records.MaterialProcessingState? ProcessingState { get; set; }

    /// <summary>
    /// Surface hardness for combat resolution. Derived from material density as a proxy.
    /// </summary>
    public double ChunkSurfaceHardness { get; set; } = 10.0;

    // WorldEntity exposes float rendering views. Resource mass and persistence must
    // use the same underlying PhysicalBase dimensions without narrowing precision.
    public new double Width
    {
        get => ((PhysicalBase)this).Width;
        set => ((PhysicalBase)this).Width = value;
    }
    public new double Height
    {
        get => ((PhysicalBase)this).Height;
        set => ((PhysicalBase)this).Height = value;
    }
    public new double Depth
    {
        get => ((PhysicalBase)this).Depth;
        set => ((PhysicalBase)this).Depth = value;
    }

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
        Width = width;
        Height = height;
        Depth = depth;
        Purity = purity;
        Yield = yield;
        DensityResolver = densityResolver;
    }

    public void BindDensityResolver(Func<DefinitionId,double> resolver)
        => DensityResolver = resolver ?? throw new ArgumentNullException(nameof(resolver));

    // -- IDamageable --
    EntityId IDamageable.DamageableId => Id;
    double IDamageable.SurfaceHardness => ChunkSurfaceHardness;
    double IDamageable.CurrentHealth => Health;
    double IDamageable.MaxHealth => MaxHealth;
    DamageableKind IDamageable.Kind => DamageableKind.WorldEntity;

    // -- IHoldable --
    EntityId IHoldable.ObjectId => Id;
    string IHoldable.DisplayName => Name;
    double IHoldable.Width => Width;
    double IHoldable.Height => Height;
    double IHoldable.Depth => Depth;

    // -- IWorldPresence --
    // Position, Rotation, Scale, IsVisible are inherited from WorldEntity and satisfy IWorldPresence directly.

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

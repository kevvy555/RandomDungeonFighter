using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Entities;

public sealed class Tile : WorldEntity, IDamageable
{
    /// <summary>Tile column in the grid. Delegates to <see cref="WorldEntity.Position"/> segment X.</summary>
    public int GridX
    {
        get => (int)Position.Segment.SegX;
        set => Position = new SpatialCoordinate(new SegmentAddress(value, Position.Segment.SegY, Position.Segment.SegZ), Position.Local);
    }

    /// <summary>Tile row in the grid. Delegates to <see cref="WorldEntity.Position"/> segment Y.</summary>
    public int GridY
    {
        get => (int)Position.Segment.SegY;
        set => Position = new SpatialCoordinate(new SegmentAddress(Position.Segment.SegX, value, Position.Segment.SegZ), Position.Local);
    }

    /// <summary>Layer depth (Z layer). Delegates to <see cref="WorldEntity.Position"/> segment Z.</summary>
    public int LayerDepth
    {
        get => (int)Position.Segment.SegZ;
        set => Position = new SpatialCoordinate(new SegmentAddress(Position.Segment.SegX, Position.Segment.SegY, value), Position.Local);
    }

    public int TileVariant { get; set; } // 0-5, which tile texture variant to use
    public TileType TileType { get; set; }
    public bool IsWalkable { get; set; }
    public bool IsOpen { get; set; }

    /// <summary>
    /// Material that this tile is made of (set during world generation from BodyMaterialProfile).
    /// Used to derive surface hardness and mining yield.
    /// Inherited from <see cref="Physical.PhysicalBase.MaterialId"/>.
    /// </summary>
    public new DefinitionId MaterialId
    {
        get => base.MaterialId;
        set => base.MaterialId = value;
    }

    /// <summary>
    /// Base structural strength of this tile's material, set during generation.
    /// Drives <see cref="SurfaceHardness"/> for IDamageable.
    /// </summary>
    public double MaterialStrength { get; set; } = 50.0;

    // IDamageable implementation

    public EntityId DamageableId => Id;

    public double SurfaceHardness => MaterialStrength;

    public double CurrentHealth => Durability;

    double IDamageable.MaxHealth => MaxDurability;

    public bool IsTargetable => IsDestructible && Durability > 0f;

    public DamageableKind Kind => DamageableKind.Tile;

    /// <summary>Minimum tile volume (m³) below which the tile is considered fully mined and opens.</summary>
    private const double OpenVolumeThreshold = 0.01;

    /// <summary>
    /// Volume removed by the last <see cref="ApplyDamage"/> call (m³).
    /// Used by <see cref="Services.MiningYieldService"/> to size the resulting resource chunk.
    /// </summary>
    public double LastRemovedVolume { get; private set; }

    public double ApplyDamage(double amount)
    {
        if (!IsTargetable || amount <= 0.0) return 0.0;

        // Durability-based damage (legacy path — kept for IDamageable contract)
        var before = Durability;
        var dealt = (float)System.Math.Min(amount, before);
        Durability = before - dealt;

        // Dimension reduction: shrink W/H/D proportionally to damage fraction
        var damageFraction = dealt / (MaxDurability > 0 ? MaxDurability : 1.0);
        double volumeBefore = Width * Height * Depth;
        var scaleFactor = System.Math.Max(0.0, 1.0 - damageFraction);
        var cubicScale = (float)System.Math.Cbrt(scaleFactor);
        Width = Width * cubicScale;
        Height = Height * cubicScale;
        Depth = Depth * cubicScale;
        double volumeAfter = Width * Height * Depth;
        LastRemovedVolume = System.Math.Max(0.0, volumeBefore - volumeAfter);

        if (Durability <= 0f || volumeAfter < OpenVolumeThreshold)
        {
            Durability = 0f;
            IsDestructible = false;
            IsOpen = true;
            IsWalkable = true;
        }

        return dealt;
    }
}

using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.WorldObjects;

public sealed class Tile : WorldObjectBase, IDamageable
{
    public int GridX { get; set; }
    public int GridY { get; set; }
    public int LayerDepth { get; set; }
    public int TileVariant { get; set; } // 0-5, which tile texture variant to use
    public TileType TileType { get; set; }
    public bool IsWalkable { get; set; }
    public bool IsOpen { get; set; }

    /// <summary>
    /// Material that this tile is made of (set during world generation from BodyMaterialProfile).
    /// Used to derive surface hardness and mining yield.
    /// </summary>
    public DefinitionId MaterialId { get; set; }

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

    public double ApplyDamage(double amount)
    {
        if (!IsTargetable || amount <= 0.0) return 0.0;

        var before = Durability;
        var dealt = (float)System.Math.Min(amount, before);
        Durability = before - dealt;

        if (Durability <= 0f)
        {
            Durability = 0f;
            IsDestructible = false;
            IsOpen = true;
            IsWalkable = true;
        }

        return dealt;
    }
}

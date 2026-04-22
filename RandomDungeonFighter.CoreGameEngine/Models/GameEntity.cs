using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Models;

/// <summary>
/// Lean base class for identity + gameplay properties.
/// Extends <see cref="PhysicalBase"/> so all game entities have dimensions, material, and mass.
/// Contains no spatial (X/Y/Z) or rendering/presentation data.
/// Spatial objects should inherit from <see cref="WorldObjects.WorldEntity"/> instead.
/// </summary>
public abstract class GameEntity : PhysicalBase
{
    public EntityId Id { get; init; } = EntityId.New();
    public string Name { get; set; } = "";
    public string ObjectType { get; set; } = "";

    /// <summary>Simple HP for non-creature types (tiles, doors, inanimate objects). Creatures override via blood system.</summary>
    public virtual float Health { get; set; } = 100f;
    /// <summary>Maximum HP for non-creature types. Creatures override via blood system.</summary>
    public virtual float MaxHealth { get; set; } = 100f;
    public float Durability { get; set; }
    public float MaxDurability { get; set; }
    public bool IsDestructible { get; set; }

    public bool IsActive { get; set; } = true;
}

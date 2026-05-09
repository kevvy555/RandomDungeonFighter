using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;

using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Entities;

/// <summary>
/// Lean base class for identity + gameplay properties.
/// Extends <see cref="PhysicalBase"/> so all game entities have dimensions, material, and mass.
/// Contains no spatial (X/Y/Z) or rendering/presentation data.
/// Spatial objects should inherit from <see cref="WorldEntity"/> instead.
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

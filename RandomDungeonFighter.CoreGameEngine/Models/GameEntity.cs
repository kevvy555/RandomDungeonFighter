using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Models;

/// <summary>
/// Lean base class for identity + gameplay properties.
/// Contains no spatial (X/Y/Z) or rendering/presentation data.
/// Spatial objects should inherit from <see cref="WorldObjects.WorldObjectBase"/> instead.
/// </summary>
public abstract class GameEntity
{
    public EntityId Id { get; init; } = EntityId.New();
    public string Name { get; set; } = "";
    public string ObjectType { get; set; } = "";

    public float Health { get; set; } = 100f;
    public float MaxHealth { get; set; } = 100f;
    public float Durability { get; set; }
    public float MaxDurability { get; set; }
    public bool IsDestructible { get; set; }

    public bool IsActive { get; set; } = true;
}

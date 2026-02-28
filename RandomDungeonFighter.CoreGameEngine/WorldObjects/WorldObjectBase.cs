using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.WorldObjects;

/// <summary>
/// Base class for objects that exist in world space (tiles, props, etc.).
/// Adds spatial, rendering, and presentation properties on top of <see cref="GameEntity"/>.
/// </summary>
public abstract class WorldObjectBase : GameEntity
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Z { get; set; }

    public float Rotation { get; set; }
    public float Scale { get; set; } = 1f;

    public float Width { get; set; }
    public float Height { get; set; }
    public float Depth { get; set; }
    public float CollisionRadius { get; set; }

    public bool IsVisible { get; set; } = true;
}

using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.WorldObjects;

/// <summary>
/// Base class for objects that exist in world space (tiles, props, etc.).
/// Adds spatial, rendering, and presentation properties on top of <see cref="GameEntity"/>.
/// </summary>
public abstract class WorldEntity : GameEntity
{
    /// <summary>
    /// Universal position: segment address + local offset within that segment.
    /// This is the canonical coordinate — X, Y, Z are convenience accessors over it.
    /// </summary>
    public SpatialCoordinate Position { get; set; } = SpatialCoordinate.None;

    /// <summary>Local X within the current segment (delegates to <see cref="Position"/>).</summary>
    public float X
    {
        get => Position.Local.X;
        set => Position = new SpatialCoordinate(Position.Segment, new LocalPosition(value, Position.Local.Y, Position.Local.Z));
    }

    /// <summary>Local Y within the current segment (delegates to <see cref="Position"/>).</summary>
    public float Y
    {
        get => Position.Local.Y;
        set => Position = new SpatialCoordinate(Position.Segment, new LocalPosition(Position.Local.X, value, Position.Local.Z));
    }

    /// <summary>Local Z within the current segment (delegates to <see cref="Position"/>).</summary>
    public float Z
    {
        get => Position.Local.Z;
        set => Position = new SpatialCoordinate(Position.Segment, new LocalPosition(Position.Local.X, Position.Local.Y, value));
    }

    public float Rotation { get; set; }
    public float Scale { get; set; } = 1f;

    /// <summary>Width in rendering units (float view of <see cref="PhysicalBase.Width"/>).</summary>
    public new float Width
    {
        get => (float)base.Width;
        set => base.Width = value;
    }

    /// <summary>Height in rendering units (float view of <see cref="PhysicalBase.Height"/>).</summary>
    public new float Height
    {
        get => (float)base.Height;
        set => base.Height = value;
    }

    /// <summary>Depth in rendering units (float view of <see cref="PhysicalBase.Depth"/>).</summary>
    public new float Depth
    {
        get => (float)base.Depth;
        set => base.Depth = value;
    }

    public float CollisionRadius { get; set; }

    public bool IsVisible { get; set; } = true;
}

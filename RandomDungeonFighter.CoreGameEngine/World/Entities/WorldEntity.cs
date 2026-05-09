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

    /// <summary>Conservative circle radius in tile space for world probes (walkability, door panels). Set to <c>max(CollisionHalfWidth, CollisionHalfDepth)</c> when using torso AABBs.</summary>
    public float CollisionRadius { get; set; }

    /// <summary>Half-width of the torso AABB in tile space. Zero means unset (fall back to <see cref="CollisionRadius"/> as a circle proxy).</summary>
    public float CollisionHalfWidth { get; set; }

    /// <summary>Half-depth of the torso AABB in tile space. Zero means unset (fall back to <see cref="CollisionRadius"/> as a circle proxy).</summary>
    public float CollisionHalfDepth { get; set; }

    public bool IsVisible { get; set; } = true;
}

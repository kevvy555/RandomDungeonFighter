using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.World;

/// <summary>
/// Lightweight simulation entity — wraps an <see cref="EntityId"/> with spatial state
/// for in-world presence. This is NOT the <see cref="Models.Character"/> data model;
/// use <see cref="WorldAdapter"/> to create one from a Character.
/// </summary>
public sealed class CharacterEntity
{
    public EntityId Id { get; }

    /// <summary>
    /// Full universal position: segment address + local offset (v4 req 7.4).
    /// </summary>
    public SpatialCoordinate Position { get; set; }

    /// <summary>Local X within the current segment. Delegates to <see cref="Position"/>.</summary>
    public float X
    {
        get => Position.Local.X;
        set => Position = new SpatialCoordinate(Position.Segment, new LocalPosition(value, Position.Local.Y, Position.Local.Z));
    }

    /// <summary>Local Y within the current segment. Delegates to <see cref="Position"/>.</summary>
    public float Y
    {
        get => Position.Local.Y;
        set => Position = new SpatialCoordinate(Position.Segment, new LocalPosition(Position.Local.X, value, Position.Local.Z));
    }

    public float CollisionRadius { get; set; } = 0.35f;

    public CharacterEntity(EntityId id, float x, float y)
        : this(id, new SpatialCoordinate(SegmentAddress.Origin, new LocalPosition(x, y, 0f)))
    {
    }

    public CharacterEntity(EntityId id, SpatialCoordinate position)
    {
        Id = id;
        Position = position;
    }
}

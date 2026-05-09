using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Spatial;

/// <summary>
/// A universally unambiguous position: segment address plus local offset within that segment.
/// This is the ONLY coordinate system in the universe (v4 req 7.2).
/// </summary>
public readonly record struct SpatialCoordinate(SegmentAddress Segment, LocalPosition Local)
{
    public SpatialCoordinate(long segX, long segY, long segZ, float x, float y, float z)
        : this(new SegmentAddress(segX, segY, segZ), new LocalPosition(x, y, z)) { }

    /// <summary>
    /// Sentinel value meaning "not placed in the world" — used for inventory items,
    /// held objects, or any entity without a current world position.
    /// </summary>
    public static readonly SpatialCoordinate None = new(SegmentAddress.Invalid, LocalPosition.Zero);

    /// <summary>
    /// Returns <see langword="true"/> if this coordinate represents a real world position
    /// (i.e. it is not <see cref="None"/>).
    /// </summary>
    public bool IsValid => Segment != SegmentAddress.Invalid;

    public override string ToString() => IsValid ? $"Seg{Segment} Local{Local}" : "None";
}

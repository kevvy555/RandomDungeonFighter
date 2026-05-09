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
/// Event hub for spatial state changes (v4 req 15.1–15.3).
/// Graphics and gameplay layers subscribe here rather than polling.
/// </summary>
public sealed class SpatialEvents
{
    /// <summary>Fired when a segment transitions between lifecycle states.</summary>
    public event Action<Segment, SegmentState, SegmentState>? SegmentStateChanged;

    /// <summary>Fired when an entity moves from one segment to another.</summary>
    public event Action<SegmentAddress, SegmentAddress>? EntitySegmentChanged;

    /// <summary>
    /// Fired when a segment transition causes one or more region boundary crossings.
    /// Parameters: regions exited (outermost first), regions entered (outermost first).
    /// </summary>
    public event Action<IReadOnlyList<Region>, IReadOnlyList<Region>>? RegionBoundaryCrossed;

    internal void RaiseSegmentStateChanged(Segment segment, SegmentState oldState, SegmentState newState)
        => SegmentStateChanged?.Invoke(segment, oldState, newState);

    internal void RaiseEntitySegmentChanged(SegmentAddress from, SegmentAddress to)
        => EntitySegmentChanged?.Invoke(from, to);

    internal void RaiseBoundaryCrossed(IReadOnlyList<Region> exited, IReadOnlyList<Region> entered)
        => RegionBoundaryCrossed?.Invoke(exited, entered);
}

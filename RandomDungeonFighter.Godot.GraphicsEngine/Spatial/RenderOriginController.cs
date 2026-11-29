using Godot;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

/// <summary>Rebases render coordinates to the focus segment origin, never changing simulation positions.</summary>
public sealed class RenderOriginController
{
    public RenderOriginController(SpatialCoordinate focus, int segmentSize, float unitsPerTile = 1f)
    {
        var normalized = SpatialCoordinateMath.Normalize(focus, segmentSize);
        Mapper = new RenderCoordinateMapper(new SpatialCoordinate(normalized.Segment, LocalPosition.Zero),
            segmentSize, unitsPerTile);
    }

    public RenderCoordinateMapper Mapper { get; private set; }

    /// <summary>Subscribers recompute transforms from canonical coordinates, not accumulated offsets.</summary>
    public event Action<RenderCoordinateMapper>? OriginChanged;

    public bool Update(SpatialCoordinate focus)
    {
        var normalized = SpatialCoordinateMath.Normalize(focus, Mapper.SegmentSize);
        if (normalized.Segment == Mapper.Origin.Segment)
            return false;

        Mapper = Mapper.WithOrigin(new SpatialCoordinate(normalized.Segment, LocalPosition.Zero));
        OriginChanged?.Invoke(Mapper);
        return true;
    }

    public Vector3 ToRender(SpatialCoordinate position) => Mapper.ToRender(position);
}

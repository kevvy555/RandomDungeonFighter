using Godot;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

/// <summary>
/// Right-handed Core (X,Y,Z) to Godot (X,Z,-Y), with positive Godot Y corresponding
/// to positive Core Z. Render positions are local to the current origin, in units per tile.
/// </summary>
public sealed class RenderCoordinateMapper
{
    public RenderCoordinateMapper(SpatialCoordinate origin, int segmentSize, float unitsPerTile = 1f)
    {
        if (!float.IsFinite(unitsPerTile) || unitsPerTile <= 0f)
            throw new ArgumentOutOfRangeException(nameof(unitsPerTile));
        SegmentSize = segmentSize;
        UnitsPerTile = unitsPerTile;
        Origin = SpatialCoordinateMath.Normalize(origin, segmentSize);
    }

    public int SegmentSize { get; }
    public float UnitsPerTile { get; }
    public SpatialCoordinate Origin { get; }

    public Vector3 ToRender(SpatialCoordinate position)
    {
        var relative = SpatialCoordinateMath.RelativeTo(position, Origin, SegmentSize);
        return new Vector3((float)(relative.X * UnitsPerTile),
            (float)(relative.Z * UnitsPerTile), (float)(-relative.Y * UnitsPerTile));
    }

    public SpatialCoordinate FromRender(Vector3 position)
        => SpatialCoordinateMath.Translate(Origin, SegmentSize,
            (double)position.X / UnitsPerTile, -(double)position.Z / UnitsPerTile,
            (double)position.Y / UnitsPerTile);

    public RenderCoordinateMapper WithOrigin(SpatialCoordinate origin)
        => new(origin, SegmentSize, UnitsPerTile);

    public static Vector3 DirectionToRender(Vector3 coreDirection)
        => new(coreDirection.X, coreDirection.Z, -coreDirection.Y);

    public static Vector3 DirectionToCore(Vector3 renderDirection)
        => new(renderDirection.X, -renderDirection.Z, renderDirection.Y);
}

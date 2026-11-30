namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Session-only blood deposits on actual supported floor cells.
/// Aggregate repeated marks per cell and colour rather than allocating every drip.</summary>
public sealed class PhysicalBloodMarks
{
    private readonly Dictionary<SegmentAddress, Dictionary<(VoxelAddress Cell, uint Colour), int>> _segments = new();

    public void Add(WorldVolumeQueries world, SpatialCoordinate position, int intensity, uint colour)
    {
        if (!position.IsValid || intensity <= 0) return;
        var cell = VoxelAddress.FromPosition(position, world.SegmentSize);
        if (world.GetKind(cell) != SegmentTileKind.Open ||
            !world.IsSolid(cell.Offset(0, 0, -1, world.SegmentSize))) return;
        if (!_segments.TryGetValue(cell.Segment, out var marks))
            _segments.Add(cell.Segment, marks = new());
        var key = (cell, colour);
        marks[key] = Math.Min(20, marks.GetValueOrDefault(key) + Math.Clamp(intensity, 4, 20));
    }

    public IEnumerable<PhysicalBloodMark> Near(SpatialCoordinate position, int size, int radius)
    {
        if (radius < 0 || radius > 128) throw new ArgumentOutOfRangeException(nameof(radius));
        var origin = VoxelAddress.FromPosition(position, size);
        var min = origin.Offset(-radius, -radius, -radius, size).Segment;
        var max = origin.Offset(radius, radius, radius, size).Segment;
        for (var z = 0L; z <= max.SegZ - min.SegZ; z++)
        for (var y = 0L; y <= max.SegY - min.SegY; y++)
        for (var x = 0L; x <= max.SegX - min.SegX; x++)
            if (_segments.TryGetValue(min.Offset(x, y, z), out var marks))
                foreach (var (key, intensity) in marks)
                {
                    var (dx, dy, dz) = SpatialCoordinateMath.RelativeTo(key.Cell.Center, position, size);
                    if (dx * dx + dy * dy + dz * dz <= (double)radius * radius)
                        yield return new PhysicalBloodMark(key.Cell, key.Colour, intensity);
                }
    }
}

public readonly record struct PhysicalBloodMark(VoxelAddress Cell, uint Colour, int Intensity);

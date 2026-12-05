using MineIT.WorldGeneration.Coordinates.Geometry;

namespace WorldEngine.Spatial;

/// <summary>Canonical position within an identified physical frame. Default means unplaced.</summary>
public readonly record struct MetricPosition
{
    public const double SegmentMetres = 1024;
    public string? FrameId { get; }
    public long SegmentX { get; }
    public long SegmentY { get; }
    public long SegmentZ { get; }
    public Vector3D Offset { get; }
    public bool IsPlaced => !string.IsNullOrWhiteSpace(FrameId);

    public MetricPosition(string frameId, long x, long y, long z, Vector3D offset)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(frameId);
        var nx = Normalize(x, offset.X);
        var ny = Normalize(y, offset.Y);
        var nz = Normalize(z, offset.Z);
        FrameId = frameId;
        SegmentX = nx.Index;
        SegmentY = ny.Index;
        SegmentZ = nz.Index;
        Offset = new(nx.Local, ny.Local, nz.Local);
    }

    public static MetricPosition Origin(string frameId) => new(frameId, 0, 0, 0, default);
    public static MetricPosition FromMetres(string frameId, Vector3D metres) => new(frameId, 0, 0, 0, metres);

    public MetricPosition Translate(Vector3D metres)
    {
        EnsurePlaced();
        return new(FrameId!, SegmentX, SegmentY, SegmentZ, Offset + metres);
    }

    public Vector3D RelativeTo(MetricPosition origin)
    {
        EnsurePlaced();
        origin.EnsurePlaced();
        if (!StringComparer.Ordinal.Equals(FrameId, origin.FrameId))
            throw new ArgumentException("Positions must share a frame.", nameof(origin));
        return new(
            Difference(SegmentX, origin.SegmentX, Offset.X, origin.Offset.X),
            Difference(SegmentY, origin.SegmentY, Offset.Y, origin.Offset.Y),
            Difference(SegmentZ, origin.SegmentZ, Offset.Z, origin.Offset.Z));
    }

    public Vector3D ToMetres() => RelativeTo(Origin(FrameId ?? throw new InvalidOperationException("Unplaced position.")));

    private void EnsurePlaced()
    {
        if (!IsPlaced) throw new InvalidOperationException("Unplaced position.");
    }

    private static double Difference(long a, long b, double local, double other) =>
        (double)((Int128)a - b) * SegmentMetres + (local - other);

    private static (long Index, double Local) Normalize(long segment, double offset)
    {
        if (!double.IsFinite(offset)) throw new ArgumentOutOfRangeException(nameof(offset));
        var carry = Math.Floor(offset / SegmentMetres);
        var index = checked(segment + checked((long)carry));
        var local = offset - carry * SegmentMetres;
        if (local >= SegmentMetres) { index = checked(index + 1); local = 0; }
        if (local < 0) { index = checked(index - 1); local += SegmentMetres; }
        return (index, local == 0 ? 0 : local);
    }
}

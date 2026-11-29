namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// A single session-scoped physical streaming window. SpatialManager owns resident
/// views; persistent body edits are independent of residency. Nonresident queries
/// are transient and do not grow the resident set.
/// </summary>
public sealed class SpatialVolumeStream : IDisposable
{
    private readonly SpatialManager _spatial;
    private readonly Func<Guid, CelestialBodyState?> _getBodyState;
    private readonly HashSet<SegmentAddress> _resident = new();
    private SegmentAddress? _center;
    private int _lastBudget;
    private bool _disposed;

    public SpatialVolumeStream(SpatialManager spatial, Func<Guid, CelestialBodyState?> getBodyState, int radius = 1)
    {
        _spatial = spatial ?? throw new ArgumentNullException(nameof(spatial));
        _getBodyState = getBodyState ?? throw new ArgumentNullException(nameof(getBodyState));
        // This is a local presentation/simulation window, not the universe generation radius.
        if (radius < 0 || radius > 8) throw new ArgumentOutOfRangeException(nameof(radius));
        Radius = radius;
        Queries = new WorldVolumeQueries(spatial.SegmentSizeTiles, GetVolume);
    }

    public int Radius { get; }
    public int ResidentCount => _resident.Count;
    public IReadOnlyCollection<SegmentAddress> ResidentAddresses => _resident.ToArray();
    public WorldVolumeQueries Queries { get; }

    public ISegmentVolume GetVolume(SegmentAddress address)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _spatial.TryGetSegment(address)?.PhysicalVolume
            ?? _spatial.CreateVolume(address, _getBodyState);
    }

    public void Update(SpatialCoordinate focus)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var center = SpatialCoordinateMath.Normalize(focus, _spatial.SegmentSizeTiles).Segment;
        var budget = _spatial.MaxGeneratedSegments;
        if (budget < 1) throw new InvalidOperationException("Physical volume budget must be positive.");
        if (_center == center && _lastBudget == budget)
            return;

        var desired = SelectAddresses(center, Radius, budget);
        var desiredSet = desired.ToHashSet();
        foreach (var old in _resident.Where(a => !desiredSet.Contains(a)).ToArray())
        {
            _spatial.ReleaseVolume(old);
            _resident.Remove(old);
        }

        foreach (var address in desired)
        {
            if (_resident.Contains(address)) continue;
            _spatial.AcquireVolume(address, _getBodyState);
            _resident.Add(address);
        }

        _center = center;
        _lastBudget = budget;
    }

    private static SegmentAddress[] SelectAddresses(SegmentAddress center, int radius, int budget)
    {
        var candidates = new List<(SegmentAddress Address, int Distance)>();
        for (var z = -radius; z <= radius; z++)
        for (var y = -radius; y <= radius; y++)
        for (var x = -radius; x <= radius; x++)
        {
            var sx = (Int128)center.SegX + x;
            var sy = (Int128)center.SegY + y;
            var sz = (Int128)center.SegZ + z;
            if (sx < long.MinValue || sx > long.MaxValue ||
                sy < long.MinValue || sy > long.MaxValue ||
                sz < long.MinValue || sz > long.MaxValue)
                continue;
            var address = new SegmentAddress((long)sx, (long)sy, (long)sz);
            if (address != SegmentAddress.Invalid)
                candidates.Add((address, x*x + y*y + z*z));
        }
        return candidates.OrderBy(c => c.Distance)
            .ThenBy(c => c.Address.SegX).ThenBy(c => c.Address.SegY).ThenBy(c => c.Address.SegZ)
            .Take(budget).Select(c => c.Address).ToArray();
    }

    public void Dispose()
    {
        if (_disposed) return;
        foreach (var address in _resident)
            _spatial.ReleaseVolume(address);
        _resident.Clear();
        _disposed = true;
    }
}

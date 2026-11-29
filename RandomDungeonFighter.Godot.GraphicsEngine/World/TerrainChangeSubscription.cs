using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Subscribes to canonical mutations, without polling or copying excavation state.</summary>
public sealed class TerrainChangeSubscription : IDisposable
{
    private readonly CelestialBodyState[] _bodies;
    private readonly int _size;
    private readonly Action<VoxelAddress> _invalidate;
    private readonly Action _invalidateAll;
    private bool _disposed;

    public TerrainChangeSubscription(IEnumerable<CelestialBodyState> bodies, int size,
        Action<VoxelAddress> invalidate, Action invalidateAll)
    {
        _bodies = bodies.Distinct().ToArray();
        _size = size > 0 ? size : throw new ArgumentOutOfRangeException(nameof(size));
        _invalidate = invalidate ?? throw new ArgumentNullException(nameof(invalidate));
        _invalidateAll = invalidateAll ?? throw new ArgumentNullException(nameof(invalidateAll));
        foreach (var body in _bodies)
        {
            body.Geometry.VoxelChanged += OnVoxel;
            body.Structures.MaterialChanged += OnVoxel;
            body.MaterialProfileChanged += _invalidateAll;
        }
    }

    private void OnVoxel(long x, long y, long z) => _invalidate(VoxelAddress.FromAbsolute(x,y,z,_size));

    public void Dispose()
    {
        if (_disposed) return;
        foreach (var body in _bodies)
        {
            body.Geometry.VoxelChanged -= OnVoxel;
            body.Structures.MaterialChanged -= OnVoxel;
            body.MaterialProfileChanged -= _invalidateAll;
        }
        _disposed = true;
    }
}

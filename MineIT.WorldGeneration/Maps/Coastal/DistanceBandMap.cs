using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Coastal;

namespace MineIT.WorldGeneration.Maps.Coastal;

public readonly record struct DistanceBandMapEntry(Vector3D UnitDirection, DistanceMapEvaluation Evaluation);

public sealed class DistanceBandMap
{
    public static readonly DistanceBandMap Empty = new(null, null);

    private readonly DistanceBandGrid? _grid;
    private readonly DistanceBandMapEntry[] _sparseEntries;

    public DistanceBandMap(IReadOnlyList<DistanceBandMapEntry> entries)
        : this(null, entries)
    {
    }

    private DistanceBandMap(DistanceBandGrid? grid, IReadOnlyList<DistanceBandMapEntry>? sparseEntries)
    {
        _grid = grid;
        _sparseEntries = sparseEntries is null || sparseEntries.Count == 0
            ? []
            : sparseEntries.ToArray();
    }

    public bool IsEmpty => _grid is null && _sparseEntries.Length == 0;

    internal DistanceBandGrid? Grid => _grid;

    internal static DistanceBandMap FromGrid(DistanceBandGrid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        return new DistanceBandMap(grid, null);
    }

    public DistanceMapEvaluation Sample(CubeSphereSurfaceAddress address)
    {
        if (_grid is not null)
            return _grid.Sample(address);

        if (_sparseEntries.Length == 0)
        {
            return new DistanceMapEvaluation(
                new CoastalMapEvaluation(CoastalRealm.Inland, CoastalBand.None),
                0d);
        }

        var queryDirection = CubeSphereProjection.ToUnitSphere(address with { ElevationMeters = 0d });
        var bestIndex = 0;
        var bestDot = double.NegativeInfinity;

        for (var i = 0; i < _sparseEntries.Length; i++)
        {
            var dot = Vector3D.Dot(queryDirection, _sparseEntries[i].UnitDirection);
            if (dot > bestDot)
            {
                bestDot = dot;
                bestIndex = i;
            }
        }

        return _sparseEntries[bestIndex].Evaluation;
    }
}

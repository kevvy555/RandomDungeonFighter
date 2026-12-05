using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;

namespace MineIT.WorldGeneration.Maps.Moisture;

public sealed class MoistureZoneMap
{
    public static readonly MoistureZoneMap Empty = new(null, null);

    private readonly MoistureZoneGrid? _grid;
    private readonly MoistureZoneMapEntry[] _sparseEntries;

    public MoistureZoneMap(IReadOnlyList<MoistureZoneMapEntry> entries)
        : this(null, entries)
    {
    }

    private MoistureZoneMap(MoistureZoneGrid? grid, IReadOnlyList<MoistureZoneMapEntry>? sparseEntries)
    {
        _grid = grid;
        _sparseEntries = sparseEntries is null || sparseEntries.Count == 0
            ? []
            : sparseEntries.ToArray();
    }

    public bool IsEmpty => _grid is null && _sparseEntries.Length == 0;

    internal MoistureZoneGrid? Grid => _grid;

    internal static MoistureZoneMap FromGrid(MoistureZoneGrid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        return new MoistureZoneMap(grid, null);
    }

    public MoistureZoneEvaluation Sample(CubeSphereSurfaceAddress address)
    {
        if (_grid is not null)
            return _grid.Sample(address);

        if (_sparseEntries.Length == 0)
            return new MoistureZoneEvaluation(0.5d, 0d);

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

public readonly record struct MoistureZoneMapEntry(
    Vector3D UnitDirection,
    MoistureZoneEvaluation Evaluation);

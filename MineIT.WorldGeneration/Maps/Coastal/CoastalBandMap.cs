using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Terrain.Coastal;

namespace MineIT.WorldGeneration.Maps.Coastal;

public readonly record struct CoastalBandMapEntry(Vector3D UnitDirection, CoastalMapEvaluation Evaluation);

public sealed class CoastalBandMap
{
  public static readonly CoastalBandMap Empty = new(null, null);

  private readonly CoastalBandGrid? _grid;
  private readonly CoastalBandMapEntry[] _sparseEntries;

  public CoastalBandMap(IReadOnlyList<CoastalBandMapEntry> entries)
      : this(null, entries)
  {
  }

  internal CoastalBandMap(CoastalBandGrid? grid, IReadOnlyList<CoastalBandMapEntry>? sparseEntries)
  {
    _grid = grid;
    _sparseEntries = sparseEntries is null || sparseEntries.Count == 0
        ? []
        : sparseEntries.ToArray();
  }

  internal static CoastalBandMap FromGrid(CoastalBandGrid grid)
  {
    ArgumentNullException.ThrowIfNull(grid);
    return new CoastalBandMap(grid, null);
  }

  public bool IsEmpty => _grid is null && _sparseEntries.Length == 0;

  internal CoastalBandGrid? Grid => _grid;

  public CoastalMapEvaluation Sample(CubeSphereSurfaceAddress address)
  {
    if (_grid is not null)
      return _grid.Sample(address);

    if (_sparseEntries.Length == 0)
      return new CoastalMapEvaluation(CoastalRealm.Inland, CoastalBand.None);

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

using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Terrain.Coastal;

namespace MineIT.WorldGeneration.Maps.Coastal;

internal sealed class DistanceBandGrid
{
    private readonly int _cellsPerEdge;
    private readonly double _faceUvExtent;
    private readonly DistanceMapEvaluation[] _cells;

    public DistanceBandGrid(
        int cellsPerEdge,
        double faceUvExtent,
        DistanceMapEvaluation[] cells)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(cellsPerEdge, 2);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(faceUvExtent, 0d);

        var expectedLength = 6 * cellsPerEdge * cellsPerEdge;
        if (cells.Length != expectedLength)
            throw new ArgumentException($"Expected {expectedLength} cells but received {cells.Length}.", nameof(cells));

        _cellsPerEdge = cellsPerEdge;
        _faceUvExtent = faceUvExtent;
        _cells = cells;
    }

    public int CellsPerEdge => _cellsPerEdge;

    public double FaceUvExtent => _faceUvExtent;

    public DistanceMapEvaluation Sample(CubeSphereSurfaceAddress address)
    {
        if (CoastalBandGridIndexing.TryResolveCellIndex(
                address.FaceId,
                address.U,
                address.V,
                _cellsPerEdge,
                _faceUvExtent,
                out var index))
            return _cells[index];

        var direction = CubeSphereProjection.ToUnitSphere(address with { ElevationMeters = 0d });
        var projected = CubeSphereProjection.FromUnitSphere(direction, 0d);
        if (CoastalBandGridIndexing.TryResolveCellIndex(
                projected.FaceId,
                projected.U,
                projected.V,
                _cellsPerEdge,
                _faceUvExtent,
                out index))
            return _cells[index];

        return new DistanceMapEvaluation(
            new CoastalMapEvaluation(CoastalRealm.Inland, CoastalBand.None),
            0d);
    }

    public DistanceMapEvaluation GetCell(CubeSphereFaceId face, int row, int col) =>
        _cells[CoastalBandGridIndexing.ToIndex(face, row, col, _cellsPerEdge)];
}

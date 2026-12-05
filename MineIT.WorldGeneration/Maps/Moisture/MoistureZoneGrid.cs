using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Maps.Coastal;

namespace MineIT.WorldGeneration.Maps.Moisture;

internal sealed class MoistureZoneGrid
{
    private readonly int _cellsPerEdge;
    private readonly double _faceUvExtent;
    private readonly MoistureZoneEvaluation[] _cells;

    public MoistureZoneGrid(
        int cellsPerEdge,
        double faceUvExtent,
        MoistureZoneEvaluation[] cells)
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

    public MoistureZoneEvaluation Sample(CubeSphereSurfaceAddress address)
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

        return new MoistureZoneEvaluation(0.5d, 0d);
    }
}

using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Features.Shared;

namespace MineIT.WorldGeneration.Coordinates.OrbitalSurvey;

public static class OrbitalSurveyCellQuantizer
{
    public sealed record QuantizedCell(
        CubeSphereFaceId FaceId,
        long CellX,
        long CellZ,
        CubeSphereSurfaceAddress CenterAddress);

    public static QuantizedCell Quantize(
        CubeSphereSurfaceAddress address,
        double planetRadiusMeters,
        double cellSizeMeters)
    {
        if (cellSizeMeters <= 0d)
            throw new ArgumentOutOfRangeException(nameof(cellSizeMeters));

        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(address, planetRadiusMeters);
        var cellX = (long)Math.Floor(local.LocalXMeters / cellSizeMeters);
        var cellZ = (long)Math.Floor(local.LocalZMeters / cellSizeMeters);
        var centerLocalX = ((cellX + 0.5d) * cellSizeMeters);
        var centerLocalZ = ((cellZ + 0.5d) * cellSizeMeters);
        var centerAddress = SurfaceFeatureLocalCoordinatesConverter.ToAddress(
            new SurfaceFeatureLocalCoordinates(local.Face, centerLocalX, centerLocalZ),
            planetRadiusMeters);

        return new QuantizedCell(local.Face, cellX, cellZ, centerAddress);
    }

    public static double DistanceFromCellCenterMeters(
        CubeSphereSurfaceAddress address,
        CubeSphereSurfaceAddress cellCenterAddress,
        double planetRadiusMeters) =>
        SurfaceDistanceMath.GreatCircleDistanceMeters(address, cellCenterAddress, planetRadiusMeters);
}

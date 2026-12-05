using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Height;

namespace MineIT.WorldGeneration.Maps.Coastal;

internal sealed class MacroOceanLandMask
{
    public MacroOceanLandMask(
        int cellsPerEdge,
        double faceUvExtent,
        double radiusMeters,
        bool[] isOcean,
        bool[] touchesOcean,
        bool[] touchesLand,
        Vector3D[] cellCenterDirections)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(cellsPerEdge, 2);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(faceUvExtent, 0d);

        var expectedLength = 6 * cellsPerEdge * cellsPerEdge;
        if (isOcean.Length != expectedLength
            || touchesOcean.Length != expectedLength
            || touchesLand.Length != expectedLength
            || cellCenterDirections.Length != expectedLength)
        {
            throw new ArgumentException("Mask arrays must contain one entry per grid cell.");
        }

        CellsPerEdge = cellsPerEdge;
        FaceUvExtent = faceUvExtent;
        RadiusMeters = radiusMeters;
        IsOcean = isOcean;
        TouchesOcean = touchesOcean;
        TouchesLand = touchesLand;
        CellCenterDirections = cellCenterDirections;
    }

    public int CellsPerEdge { get; }

    public double FaceUvExtent { get; }

    public double RadiusMeters { get; }

    public bool[] IsOcean { get; }

    public bool[] TouchesOcean { get; }

    public bool[] TouchesLand { get; }

    public Vector3D[] CellCenterDirections { get; }
}

internal static class MacroOceanLandMaskBuilder
{
    public static MacroOceanLandMask Build(
        PlanetDefinition planet,
        int cellsPerEdge,
        double faceUvExtent)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentOutOfRangeException.ThrowIfLessThan(cellsPerEdge, 2);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(faceUvExtent, 0d);

        var seaLevel = planet.Terrain.Profile.SeaLevelMeters;
        var cellCount = cellsPerEdge * cellsPerEdge;
        var totalCells = 6 * cellCount;
        var isOcean = new bool[totalCells];
        var cellCenterDirections = new Vector3D[totalCells];

        foreach (CubeSphereFaceId face in Enum.GetValues<CubeSphereFaceId>())
        {
            for (var row = 0; row < cellsPerEdge; row++)
            {
                for (var col = 0; col < cellsPerEdge; col++)
                {
                    var index = CoastalBandGridIndexing.ToIndex(face, row, col, cellsPerEdge);
                    var address = CreateCellCenterAddress(face, row, col, cellsPerEdge, faceUvExtent);
                    var unitDirection = CubeSphereProjection.ToUnitSphere(address);
                    cellCenterDirections[index] = unitDirection;
                    var macroShelf = TerrainHeightEvaluation.EvaluateMacroShelfHeightMeters(
                        planet,
                        unitDirection);
                    isOcean[index] = macroShelf < seaLevel;
                }
            }
        }

        var touchesOcean = new bool[totalCells];
        var touchesLand = new bool[totalCells];
        MarkAdjacency(isOcean, touchesOcean, touchesLand, cellsPerEdge, faceUvExtent);

        return new MacroOceanLandMask(
            cellsPerEdge,
            faceUvExtent,
            planet.RadiusMeters,
            isOcean,
            touchesOcean,
            touchesLand,
            cellCenterDirections);
    }

    private static void MarkAdjacency(
        bool[] isOcean,
        bool[] touchesOcean,
        bool[] touchesLand,
        int cellsPerEdge,
        double faceUvExtent)
    {
        ReadOnlySpan<(int DeltaRow, int DeltaCol)> offsets =
        [
            (-1, 0),
            (1, 0),
            (0, -1),
            (0, 1),
        ];

        foreach (CubeSphereFaceId face in Enum.GetValues<CubeSphereFaceId>())
        {
            for (var row = 0; row < cellsPerEdge; row++)
            {
                for (var col = 0; col < cellsPerEdge; col++)
                {
                    var index = CoastalBandGridIndexing.ToIndex(face, row, col, cellsPerEdge);
                    foreach (var (deltaRow, deltaCol) in offsets)
                    {
                        var neighborAddress = CoastalBandGridIndexing.ResolveNeighborAddress(
                            face,
                            row,
                            col,
                            deltaRow,
                            deltaCol,
                            cellsPerEdge,
                            faceUvExtent);
                        if (!TryResolveOcean(isOcean, neighborAddress, cellsPerEdge, faceUvExtent, out var neighborOcean))
                            continue;

                        if (isOcean[index])
                        {
                            if (!neighborOcean)
                                touchesLand[index] = true;
                        }
                        else if (neighborOcean)
                        {
                            touchesOcean[index] = true;
                        }
                    }
                }
            }
        }
    }

    private static bool TryResolveOcean(
        bool[] isOcean,
        CubeSphereSurfaceAddress address,
        int cellsPerEdge,
        double faceUvExtent,
        out bool ocean)
    {
        ocean = false;
        if (!CoastalBandGridIndexing.TryResolveCellIndex(
                address.FaceId,
                address.U,
                address.V,
                cellsPerEdge,
                faceUvExtent,
                out var index))
            return false;

        ocean = isOcean[index];
        return true;
    }

    private static CubeSphereSurfaceAddress CreateCellCenterAddress(
        CubeSphereFaceId face,
        int row,
        int col,
        int cellsPerEdge,
        double faceUvExtent)
    {
        var span = faceUvExtent * 2d;
        var u = Lerp(-faceUvExtent, faceUvExtent, (col + 0.5d) / cellsPerEdge);
        var v = Lerp(-faceUvExtent, faceUvExtent, (row + 0.5d) / cellsPerEdge);
        return new CubeSphereSurfaceAddress(face, u, v, 0d);
    }

    private static double Lerp(double min, double max, double t) => min + ((max - min) * t);
}

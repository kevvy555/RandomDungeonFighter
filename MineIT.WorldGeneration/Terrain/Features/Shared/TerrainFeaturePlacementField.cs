using System.Collections.Concurrent;

namespace MineIT.WorldGeneration.Terrain.Features.Shared;

/// <summary>
/// Coarse, cached dry-land grid used to place discrete surface features without per-candidate height rejection.
/// Future feature providers (canyons, craters, etc.) should query this field instead of sampling full terrain per attempt.
/// </summary>
public sealed class TerrainFeaturePlacementField
{
    private static readonly IReadOnlyList<DryLandPlacementCell> EmptyCells = Array.Empty<DryLandPlacementCell>();

    private readonly PlanetDefinition _planet;
    private readonly IMountainRangeFeatureProvider _mountainRanges;
    private readonly double _cellSizeMeters;
    private readonly double _minimumDryHeightMeters;
    private readonly double _fastRejectThresholdMeters;
    private readonly bool _requiresDryLandFeatures;
    private readonly ConcurrentDictionary<SurfaceFeatureRegionIndex, IReadOnlyList<DryLandPlacementCell>> _dryLandCellsByRegion = new();

    public TerrainFeaturePlacementField(PlanetDefinition planet, IMountainRangeFeatureProvider mountainRanges)
    {
        _planet = planet;
        _mountainRanges = mountainRanges;
        _cellSizeMeters = TerrainTuning.FeaturePlacementCellSizeMeters;
        _requiresDryLandFeatures = BasinPlacementSuitability.RequiresDryLandBasinPlacement(planet);
        var seaLevel = planet.Terrain.Profile.SeaLevelMeters;
        _minimumDryHeightMeters = seaLevel + TerrainTuning.MinBasinCenterDryClearanceMeters;
        _fastRejectThresholdMeters = seaLevel - TerrainTuning.UnderwaterBasinFastRejectMarginMeters;
    }

    public bool RequiresDryLandFeatures => _requiresDryLandFeatures;

    public IReadOnlyList<DryLandPlacementCell> GetDryLandPlacementCells(
        SurfaceFeatureRegionIndex region,
        SurfaceFeatureRegionGrid featureRegionGrid)
    {
        if (!_requiresDryLandFeatures)
            return EmptyCells;

        return _dryLandCellsByRegion.GetOrAdd(region, _ => BuildDryLandCells(region, featureRegionGrid));
    }

    public bool IsDryLandFeatureAllowedAt(SurfaceFeatureLocalCoordinates local)
    {
        if (!_requiresDryLandFeatures)
            return true;

        return ClassifyPlacementCell(local) == PlacementCellKind.DryLand;
    }

    private IReadOnlyList<DryLandPlacementCell> BuildDryLandCells(
        SurfaceFeatureRegionIndex region,
        SurfaceFeatureRegionGrid featureRegionGrid)
    {
        var halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(_planet.RadiusMeters);
        var regionSize = featureRegionGrid.RegionSizeMeters;
        var originX = (region.RegionX * regionSize) - halfEdge;
        var originZ = (region.RegionZ * regionSize) - halfEdge;
        var cellsPerSide = Math.Max(1, (int)Math.Ceiling(regionSize / _cellSizeMeters));
        var cells = new List<DryLandPlacementCell>(cellsPerSide * cellsPerSide);

        for (var cellX = 0; cellX < cellsPerSide; cellX++)
        {
            for (var cellZ = 0; cellZ < cellsPerSide; cellZ++)
            {
                var centerX = originX + ((cellX + 0.5d) * _cellSizeMeters);
                var centerZ = originZ + ((cellZ + 0.5d) * _cellSizeMeters);
                var local = new SurfaceFeatureLocalCoordinates(region.Face, centerX, centerZ);
                if (ClassifyPlacementCell(local) == PlacementCellKind.DryLand)
                    cells.Add(new DryLandPlacementCell(centerX, centerZ));
            }
        }

        return cells.Count == 0 ? EmptyCells : cells;
    }

    private PlacementCellKind ClassifyPlacementCell(SurfaceFeatureLocalCoordinates local)
    {
        var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, _planet.RadiusMeters);
        var unitDirection = CubeSphereProjection.ToUnitSphere(address);
        var macroHeight = TerrainHeightEvaluation.EvaluateMacroPlacementHeightMeters(_planet, unitDirection);

        if (macroHeight >= _minimumDryHeightMeters)
            return PlacementCellKind.DryLand;

        if (macroHeight < _fastRejectThresholdMeters)
            return PlacementCellKind.DeepWater;

        var noiseHeight = TerrainHeightEvaluation.EvaluateNoiseLayers(_planet, unitDirection).HeightMeters;
        if (noiseHeight >= _minimumDryHeightMeters)
            return PlacementCellKind.DryLand;

        var detailedHeight = noiseHeight + EvaluateFeatureMountainMeters(local, address, unitDirection);
        return detailedHeight >= _minimumDryHeightMeters
            ? PlacementCellKind.DryLand
            : PlacementCellKind.DeepWater;
    }

    private double EvaluateFeatureMountainMeters(
        SurfaceFeatureLocalCoordinates local,
        CubeSphereSurfaceAddress address,
        Vector3D unitDirection)
    {
        return TerrainHeightEvaluation.EvaluateFeatureMountainContribution(
            _planet,
            _mountainRanges,
            new SurfaceSampleRequest(_planet.PlanetId, address),
            unitDirection,
            local).Meters;
    }

    private enum PlacementCellKind
    {
        DeepWater,
        DryLand,
    }
}

public readonly record struct DryLandPlacementCell(double LocalXMeters, double LocalZMeters);

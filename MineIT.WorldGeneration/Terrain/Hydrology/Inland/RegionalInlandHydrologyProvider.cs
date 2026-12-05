using System.Collections.Concurrent;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Terrain.Features.Mountains;
using MineIT.WorldGeneration.Terrain.Features.Shared;
using MineIT.WorldGeneration.Terrain.Height;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.WorldGeneration.Terrain.Hydrology.Inland;

/// <summary>
/// Lazy regional inland hydrology: D8 flow, accumulation, sinks, spill-based lake fill.
/// Shared across chunks via region cache. River fields reserved for P1.
/// </summary>
public sealed class RegionalInlandHydrologyProvider : IInlandHydrologyProvider
{
    private readonly PlanetDefinition _planet;
    private readonly IMountainRangeFeatureProvider _mountainRanges;
    private readonly SurfaceFeatureRegionGrid _regionGrid;
    private readonly ConcurrentDictionary<SurfaceFeatureRegionIndex, Lazy<HydroRegionTile>> _regionCache = new();
    private readonly double _halfEdge;
    private readonly double _cellSize;
    private readonly int _halo;
    private readonly bool _supportsOpenOcean;

    public RegionalInlandHydrologyProvider(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges)
    {
        _planet = planet;
        _mountainRanges = mountainRanges;
        _regionGrid = new SurfaceFeatureRegionGrid(
            InlandHydrologyTuning.RegionSizeMeters,
            planet.RadiusMeters);
        _halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(planet.RadiusMeters);
        _cellSize = InlandHydrologyTuning.CellSizeMeters;
        _halo = InlandHydrologyTuning.HaloCells;
        _supportsOpenOcean =
            planet.ResolvedFeatureFlags.EnableOceanOpenWater
            && OpenOceanSupportEvaluator.SupportsOpenOcean(planet);
    }

    public InlandHydrologySample Sample(SurfaceSampleRequest request, double terrainHeightMeters)
    {
        var local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(request.Address, _planet.RadiusMeters);
        var region = _regionGrid.GetRegionIndex(local);
        var tile = GetOrBuildRegion(region);
        if (!tile.TryResolveStandingWater(
                local.LocalXMeters,
                local.LocalZMeters,
                terrainHeightMeters,
                out var cell,
                out var depth,
                out var waterBodyId))
            return InlandHydrologySample.None;

        return new InlandHydrologySample(
            cell,
            depth,
            waterBodyId);
    }

    public void WarmRegionsForLocalBounds(
        CubeSphereFaceId face,
        double minLocalXMeters,
        double maxLocalXMeters,
        double minLocalZMeters,
        double maxLocalZMeters)
    {
        var minRegionX = (int)Math.Floor((minLocalXMeters + _halfEdge) / _regionGrid.RegionSizeMeters);
        var maxRegionX = (int)Math.Floor((maxLocalXMeters + _halfEdge) / _regionGrid.RegionSizeMeters);
        var minRegionZ = (int)Math.Floor((minLocalZMeters + _halfEdge) / _regionGrid.RegionSizeMeters);
        var maxRegionZ = (int)Math.Floor((maxLocalZMeters + _halfEdge) / _regionGrid.RegionSizeMeters);

        for (var regionZ = minRegionZ; regionZ <= maxRegionZ; regionZ++)
        {
            for (var regionX = minRegionX; regionX <= maxRegionX; regionX++)
                GetOrBuildRegion(new SurfaceFeatureRegionIndex(face, regionX, regionZ));
        }
    }

    private HydroRegionTile GetOrBuildRegion(SurfaceFeatureRegionIndex region) =>
        _regionCache.GetOrAdd(
            region,
            r => new Lazy<HydroRegionTile>(
                () => BuildRegion(r),
                LazyThreadSafetyMode.ExecutionAndPublication)).Value;

    private HydroRegionTile BuildRegion(SurfaceFeatureRegionIndex region)
    {
        var originX = (region.RegionX * _regionGrid.RegionSizeMeters) - _halfEdge;
        var originZ = (region.RegionZ * _regionGrid.RegionSizeMeters) - _halfEdge;
        var interiorCells = Math.Max(1, (int)Math.Round(_regionGrid.RegionSizeMeters / _cellSize));
        var stride = interiorCells + (_halo * 2);
        var extent = stride * _cellSize;
        var gridOriginX = originX - (_halo * _cellSize);
        var gridOriginZ = originZ - (_halo * _cellSize);

        // Hydro tiles span 16 km; warm mountain feature regions for the full tile before height bake.
        WarmMountainFeatures(region.Face, gridOriginX, gridOriginX + extent, gridOriginZ, gridOriginZ + extent);

        var cells = new HydroCell[stride * stride];
        var seaLevel = _planet.Terrain.Profile.SeaLevelMeters;

        for (var z = 0; z < stride; z++)
        {
            for (var x = 0; x < stride; x++)
            {
                var localX = originX + ((x - _halo + 0.5d) * _cellSize);
                var localZ = originZ + ((z - _halo + 0.5d) * _cellSize);
                var local = new SurfaceFeatureLocalCoordinates(region.Face, localX, localZ);
                var address = SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, _planet.RadiusMeters);
                var direction = CubeSphereProjection.ToUnitSphere(address);
                var elevation = SampleHydroHeight(address, direction, local);
                var moisture = MoistureZoneMapSampler.Sample(_planet, direction);
                var isOcean = _supportsOpenOcean && elevation < seaLevel;
                cells[(z * stride) + x] = new HydroCell(
                    ElevationMeters: elevation,
                    Rainfall01: moisture.Rainfall01,
                    Evaporation01: moisture.Evaporation01,
                    FlowTargetIndex: -1,
                    FlowAccumulation: 0d,
                    IsOcean: isOcean,
                    IsSink: false,
                    IsLake: false,
                    WaterLevelMeters: isOcean ? seaLevel : 0d,
                    LakeId: 0,
                    EquivalentMajorRadiusMeters: 0d,
                    HasOutflow: false,
                    SpillCellIndex: -1,
                    IsRiver: false,
                    RiverId: 0,
                    RiverWidthMeters: 0d,
                    RiverDepthMeters: 0d);
            }
        }

        cells = InlandHydrologySolver.Solve(cells, stride, _cellSize);
        var waterBodyIds = CreateWaterBodyIds(region, interiorCells, stride, cells);

        return new HydroRegionTile(
            gridOriginX,
            gridOriginZ,
            _cellSize,
            stride,
            _halo,
            interiorCells,
            cells,
            waterBodyIds);
    }

    private SurfaceWaterBodyId[] CreateWaterBodyIds(
        SurfaceFeatureRegionIndex region,
        int interiorCells,
        int stride,
        HydroCell[] cells)
    {
        var canonicalSinkByLakeId = new Dictionary<int, int>();
        for (var index = 0; index < cells.Length; index++)
        {
            var cell = cells[index];
            if (!cell.IsLake || !cell.IsSink)
                continue;

            if (!canonicalSinkByLakeId.TryGetValue(cell.LakeId, out var current)
                || IsEarlierCanonicalSink(index, current, stride, cells))
            {
                canonicalSinkByLakeId[cell.LakeId] = index;
            }
        }

        var idByLakeId = new Dictionary<int, SurfaceWaterBodyId>(canonicalSinkByLakeId.Count);
        var canonicalAddressById = new Dictionary<SurfaceWaterBodyId, (long X, long Z)>();
        foreach (var (lakeId, sinkIndex) in canonicalSinkByLakeId)
        {
            var sinkX = sinkIndex % stride;
            var sinkZ = sinkIndex / stride;
            var globalX = ((long)region.RegionX * interiorCells) + sinkX - _halo;
            var globalZ = ((long)region.RegionZ * interiorCells) + sinkZ - _halo;
            var waterBodyId = SurfaceWaterBodyId.FromRegionalHydrologyCell(
                _planet.PlanetId,
                _planet.GenerationVersion,
                region.Face,
                region.RegionX,
                region.RegionZ,
                globalX,
                globalZ);

            if (canonicalAddressById.TryGetValue(waterBodyId, out var existing)
                && existing != (globalX, globalZ))
            {
                throw new InvalidOperationException(
                    "Two regional lakes resolved to the same surface-water identity.");
            }

            canonicalAddressById[waterBodyId] = (globalX, globalZ);
            idByLakeId[lakeId] = waterBodyId;
        }

        var waterBodyIds = new SurfaceWaterBodyId[cells.Length];
        for (var index = 0; index < cells.Length; index++)
        {
            var cell = cells[index];
            if (!cell.IsLake)
                continue;

            if (!idByLakeId.TryGetValue(cell.LakeId, out var waterBodyId))
            {
                throw new InvalidOperationException(
                    $"Regional lake {cell.LakeId} has no canonical sink cell.");
            }

            waterBodyIds[index] = waterBodyId;
        }

        return waterBodyIds;
    }

    private static bool IsEarlierCanonicalSink(
        int candidateIndex,
        int currentIndex,
        int stride,
        HydroCell[] cells)
    {
        var elevationComparison = cells[candidateIndex].ElevationMeters.CompareTo(
            cells[currentIndex].ElevationMeters);
        if (elevationComparison != 0)
            return elevationComparison < 0;

        var candidateZ = candidateIndex / stride;
        var currentZ = currentIndex / stride;
        if (candidateZ != currentZ)
            return candidateZ < currentZ;

        return (candidateIndex % stride) < (currentIndex % stride);
    }

    private void WarmMountainFeatures(
        CubeSphereFaceId face,
        double minLocalX,
        double maxLocalX,
        double minLocalZ,
        double maxLocalZ)
    {
        if (!_planet.ResolvedFeatureFlags.EnableElevationPlacedMountains)
            return;

        switch (_mountainRanges)
        {
            case DeterministicMountainRangeFeatureProvider deterministic:
                deterministic.WarmRegionsForLocalBounds(face, minLocalX, maxLocalX, minLocalZ, maxLocalZ);
                break;
            case TectonicBoundaryMountainFeatureProvider tectonic:
                tectonic.WarmRegionsForLocalBounds(face, minLocalX, maxLocalX, minLocalZ, maxLocalZ);
                break;
        }
    }

    private double SampleHydroHeight(
        CubeSphereSurfaceAddress address,
        Vector3D unitDirection,
        SurfaceFeatureLocalCoordinates local)
    {
        var evaluation = TerrainHeightEvaluation.EvaluateNoiseLayers(_planet, unitDirection);
        var height = evaluation.HeightMeters;

        if (_planet.ResolvedFeatureFlags.EnableElevationPlacedMountains)
        {
            var request = new SurfaceSampleRequest(_planet.PlanetId, address);
            var mountains = TerrainHeightEvaluation.EvaluateFeatureMountainContribution(
                _planet,
                _mountainRanges,
                request,
                unitDirection,
                local);
            height = SurfaceRules1Through6HeightEvaluator.ApplyProceduralMountainSuppression(
                evaluation,
                mountains.UpliftMask,
                _planet.Terrain.Profile.MountainRangeFrequency,
                _planet);
            height += mountains.Meters;
        }

        return height;
    }

    private sealed class HydroRegionTile(
        double originX,
        double originZ,
        double cellSize,
        int stride,
        int halo,
        int interiorCells,
        HydroCell[] cells,
        SurfaceWaterBodyId[] waterBodyIds)
    {
        /// <summary>
        /// Standing water exists only inside the authoritative lake cell containing the query.
        /// </summary>
        public bool TryResolveStandingWater(
            double localXMeters,
            double localZMeters,
            double terrainHeightMeters,
            out HydroCell cell,
            out double depth,
            out SurfaceWaterBodyId waterBodyId)
        {
            cell = HydroCell.Empty;
            depth = 0d;
            waterBodyId = SurfaceWaterBodyId.None;

            if (!AuthoritativeHydroFootprint.TryGetLakeCell(
                    localXMeters,
                    localZMeters,
                    originX,
                    originZ,
                    cellSize,
                    stride,
                    cells,
                    waterBodyIds,
                    out var x,
                    out var z,
                    out var lake,
                    out var lakeId))
                return false;

            if (!IsInteriorIndex(x, z))
                return false;

            depth = Math.Max(0d, lake.WaterLevelMeters - terrainHeightMeters);
            if (depth <= 0d)
                return false;

            cell = lake;
            waterBodyId = lakeId;
            return true;
        }

        private bool IsInteriorIndex(int x, int z) =>
            x >= halo
            && z >= halo
            && x < halo + interiorCells
            && z < halo + interiorCells;
    }
}

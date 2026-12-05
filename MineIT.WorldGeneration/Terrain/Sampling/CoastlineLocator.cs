using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Coastal;
using MineIT.WorldGeneration.Terrain.Height;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.WorldGeneration.Terrain.Sampling;

public readonly record struct CoastlineLocateResult(
    CubeSphereSurfaceAddress Address,
    SurfaceSample Sample,
    double CoastDistanceMeters);

/// <summary>
/// Finds open-ocean coastline points by scanning a per-face grid for an ocean/land
/// transition, then bisecting between the wet and dry samples to converge on the
/// actual water edge. Lakes and enclosed basins are ignored.
/// </summary>
public static class CoastlineLocator
{
    public const int DefaultGridResolution = 24;

    private const int RefineIterations = 22;
    private const double FaceUvExtent = 0.92d;

    public static CoastlineLocateResult? TryFindFirstOpenOceanCoastline(
        PlanetDefinition planet,
        IPlanetSurfaceSampler sampler,
        int gridResolution = DefaultGridResolution)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentNullException.ThrowIfNull(sampler);

        if (!planet.ResolvedFeatureFlags.EnableOceanOpenWater)
            return null;

        var seaLevel = planet.Terrain.Profile.SeaLevelMeters;
        var steps = Math.Max(2, gridResolution);

        CoastlineLocateResult? shallowestOcean = null;

        foreach (CubeSphereFaceId face in Enum.GetValues<CubeSphereFaceId>())
        {
            var stride = steps + 1;
            var cells = new CellSample[stride * stride];
            for (var row = 0; row <= steps; row++)
            {
                for (var col = 0; col <= steps; col++)
                {
                    var u = Lerp(-FaceUvExtent, FaceUvExtent, col / (double)steps);
                    var v = Lerp(-FaceUvExtent, FaceUvExtent, row / (double)steps);
                    var address = new CubeSphereSurfaceAddress(face, u, v, 0d);
                    var sample = sampler.Sample(new SurfaceSampleRequest(planet.PlanetId, address));
                    cells[(row * stride) + col] = new CellSample(address, sample);

                    if (IsOceanWater(sample))
                        shallowestOcean = SelectShallowerOcean(shallowestOcean, address, sample, seaLevel);
                }
            }

            var coastline = ScanFaceForCoastline(planet, sampler, cells, stride, steps, seaLevel);
            if (coastline is not null)
                return coastline;
        }

        return shallowestOcean;
    }

    private static CoastlineLocateResult? ScanFaceForCoastline(
        PlanetDefinition planet,
        IPlanetSurfaceSampler sampler,
        CellSample[] cells,
        int stride,
        int steps,
        double seaLevel)
    {
        for (var row = 0; row <= steps; row++)
        {
            for (var col = 0; col <= steps; col++)
            {
                var current = cells[(row * stride) + col];
                if (!IsOceanWater(current.Sample))
                    continue;

                if (col < steps)
                {
                    var result = TryResolveTransition(planet, sampler, current, cells[(row * stride) + col + 1], seaLevel);
                    if (result is not null)
                        return result;
                }

                if (row < steps)
                {
                    var result = TryResolveTransition(planet, sampler, current, cells[((row + 1) * stride) + col], seaLevel);
                    if (result is not null)
                        return result;
                }
            }
        }

        return null;
    }

    private static CoastlineLocateResult? TryResolveTransition(
        PlanetDefinition planet,
        IPlanetSurfaceSampler sampler,
        CellSample oceanCell,
        CellSample neighborCell,
        double seaLevel)
    {
        CellSample wet;
        CellSample dry;
        if (IsOceanWater(oceanCell.Sample) && IsCoastLand(neighborCell.Sample))
        {
            wet = oceanCell;
            dry = neighborCell;
        }
        else if (IsOceanWater(neighborCell.Sample) && IsCoastLand(oceanCell.Sample))
        {
            wet = neighborCell;
            dry = oceanCell;
        }
        else
        {
            return null;
        }

        return RefineShoreline(planet, sampler, wet.Address, dry.Address, seaLevel);
    }

    private static CoastlineLocateResult RefineShoreline(
        PlanetDefinition planet,
        IPlanetSurfaceSampler sampler,
        CubeSphereSurfaceAddress wetAddress,
        CubeSphereSurfaceAddress dryAddress,
        double seaLevel)
    {
        var wetU = wetAddress.U;
        var wetV = wetAddress.V;
        var dryU = dryAddress.U;
        var dryV = dryAddress.V;
        var dryEdge = dryAddress;
        var dryEdgeSample = sampler.Sample(new SurfaceSampleRequest(planet.PlanetId, dryEdge));
        var hasCoastLandEdge = IsCoastLand(dryEdgeSample);
        var coastLandEdge = dryEdge;
        var coastLandSample = dryEdgeSample;

        for (var i = 0; i < RefineIterations; i++)
        {
            var midU = (wetU + dryU) * 0.5d;
            var midV = (wetV + dryV) * 0.5d;
            var midAddress = new CubeSphereSurfaceAddress(wetAddress.FaceId, midU, midV, 0d);
            var midSample = sampler.Sample(new SurfaceSampleRequest(planet.PlanetId, midAddress));

            if (IsOceanWater(midSample))
            {
                wetU = midU;
                wetV = midV;
            }
            else if (IsCoastLand(midSample))
            {
                dryU = midU;
                dryV = midV;
                dryEdge = midAddress;
                dryEdgeSample = midSample;
                hasCoastLandEdge = true;
                coastLandEdge = midAddress;
                coastLandSample = midSample;
            }
            else
            {
                wetU = midU;
                wetV = midV;
            }
        }

        if (hasCoastLandEdge)
        {
            dryEdge = coastLandEdge;
            dryEdgeSample = coastLandSample;
        }

        var dryEdgeUnitDirection = CubeSphereProjection.ToUnitSphere(dryEdge);
        var macroShelfHeight = TerrainHeightEvaluation.EvaluateMacroShelfHeightMeters(planet, dryEdgeUnitDirection);
        var coastDistance = Math.Abs(macroShelfHeight - seaLevel);
        return new CoastlineLocateResult(dryEdge, dryEdgeSample, coastDistance);
    }

    private static CoastlineLocateResult? SelectShallowerOcean(
        CoastlineLocateResult? current,
        CubeSphereSurfaceAddress address,
        SurfaceSample sample,
        double seaLevel)
    {
        var distance = sample.WaterDepthMeters;
        if (current is null || distance < current.Value.CoastDistanceMeters)
            return new CoastlineLocateResult(address, sample, distance);

        return current;
    }

    internal static bool IsOceanWater(SurfaceSample sample) =>
        IsOpenOceanContext(sample) && sample.WaterDepthMeters > TerrainTuning.DeepWaterDepthMeters;

    internal static bool IsCoastLand(SurfaceSample sample) =>
        sample.CoastalRealm == CoastalRealm.Coast
        && sample.WaterDepthMeters <= TerrainTuning.DeepWaterDepthMeters;

    internal static bool IsOpenOceanContext(SurfaceSample sample)
    {
        if (sample.WaterBodyKind is SurfaceWaterBodyKind.Lake
            or SurfaceWaterBodyKind.FrozenBasin
            or SurfaceWaterBodyKind.DryBasin)
            return false;

        if (sample.WaterBodyKind == SurfaceWaterBodyKind.Ocean)
            return true;

        return sample.WaterDepthMeters > 0d && sample.IsBelowSeaLevel;
    }

    private static double Lerp(double min, double max, double t) => min + ((max - min) * t);

    private readonly record struct CellSample(CubeSphereSurfaceAddress Address, SurfaceSample Sample);
}

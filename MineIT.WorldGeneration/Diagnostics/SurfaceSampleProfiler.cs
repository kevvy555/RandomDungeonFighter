using System.Diagnostics;

namespace MineIT.WorldGeneration.Diagnostics;

public static class SurfaceSampleProfiler
{
    public const int DefaultWarmupSamples = 20;
    public const int DefaultMeasuredSamples = 400;

    public static SurfaceSampleProfileReport ProfileScenario(
        ProceduralSurfaceProvider provider,
        IReadOnlyList<CubeSphereSurfaceAddress> addresses,
        string scenario,
        bool includeSlope,
        int warmupSamples = DefaultWarmupSamples,
        int measuredSamples = DefaultMeasuredSamples)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(addresses);

        if (addresses.Count == 0)
            throw new ArgumentException("At least one address is required.", nameof(addresses));

        RunSamples(provider, addresses, includeSlope, warmupSamples);

        Stopwatch stopwatch = Stopwatch.StartNew();
        for (int index = 0; index < measuredSamples; index++)
        {
            CubeSphereSurfaceAddress address = addresses[index % addresses.Count];
            SurfaceSampleRequest request = new(provider.Planet.PlanetId, address, includeSlope);
            _ = provider.Sample(request);
        }

        stopwatch.Stop();
        return new SurfaceSampleProfileReport(
            scenario,
            measuredSamples,
            stopwatch.Elapsed.TotalMilliseconds,
            Array.Empty<SurfaceSamplePhaseTiming>());
    }

    public static IReadOnlyList<CubeSphereSurfaceAddress> CreateForestPlacementAddresses(
        PlanetDefinition planet,
        CubeSphereChunkCoordinate chunkCoordinate,
        CubeSphereChunkAddressing chunkAddressing,
        ForestTreeTuning tuning)
    {
        (double MinU, double MaxU, double MinV, double MaxV) bounds = chunkAddressing.GetChunkUvBounds(chunkCoordinate);
        double halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(planet.RadiusMeters);
        double minLocalX = bounds.MinU * halfEdge;
        double maxLocalX = bounds.MaxU * halfEdge;
        double minLocalZ = bounds.MinV * halfEdge;
        double maxLocalZ = bounds.MaxV * halfEdge;

        double margin = tuning.JitterMeters;
        int minCellX = (int)Math.Floor((minLocalX + halfEdge - margin) / tuning.CellSizeMeters);
        int maxCellX = (int)Math.Floor((maxLocalX + halfEdge + margin) / tuning.CellSizeMeters);
        int minCellZ = (int)Math.Floor((minLocalZ + halfEdge - margin) / tuning.CellSizeMeters);
        int maxCellZ = (int)Math.Floor((maxLocalZ + halfEdge + margin) / tuning.CellSizeMeters);

        List<CubeSphereSurfaceAddress> addresses = new();
        for (int cellZ = minCellZ; cellZ <= maxCellZ; cellZ++)
        {
            for (int cellX = minCellX; cellX <= maxCellX; cellX++)
            {
                double centerX = ((cellX + 0.5d) * tuning.CellSizeMeters) - halfEdge;
                double centerZ = ((cellZ + 0.5d) * tuning.CellSizeMeters) - halfEdge;
                SurfaceFeatureLocalCoordinates local = new(
                    chunkCoordinate.FaceId,
                    centerX,
                    centerZ);
                addresses.Add(
                    SurfaceFeatureLocalCoordinatesConverter.ToAddress(local, planet.RadiusMeters));
            }
        }

        return addresses;
    }

    private static void RunSamples(
        ProceduralSurfaceProvider provider,
        IReadOnlyList<CubeSphereSurfaceAddress> addresses,
        bool includeSlope,
        int sampleCount)
    {
        for (int index = 0; index < sampleCount; index++)
        {
            CubeSphereSurfaceAddress address = addresses[index % addresses.Count];
            SurfaceSampleRequest request = new(provider.Planet.PlanetId, address, includeSlope);
            _ = provider.Sample(request);
        }
    }
}

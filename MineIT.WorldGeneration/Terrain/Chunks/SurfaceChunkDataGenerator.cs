
namespace MineIT.WorldGeneration.Terrain.Chunks;

public sealed class SurfaceChunkDataGenerator
{
    public SurfaceChunkData Generate(
        PlanetDefinition planet,
        CubeSphereChunkCoordinate coordinate,
        IPlanetSurfaceSampler surfaceProvider,
        CubeSphereChunkAddressing chunkAddressing,
        int resolution,
        bool includeForestTrees = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(planet);
        ArgumentNullException.ThrowIfNull(surfaceProvider);
        ArgumentNullException.ThrowIfNull(chunkAddressing);

        var segmentCount = Math.Max(resolution, 1);
        var chunkSize = chunkAddressing.ChunkSizeMeters;
        var spacingMeters = chunkSize / segmentCount;
        var step = 2d / (chunkAddressing.TilesPerFaceEdge * (long)segmentCount);
        var baseGlobalU = coordinate.X * (long)segmentCount;
        var baseGlobalV = coordinate.Y * (long)segmentCount;
        var sampleEdge = segmentCount + 1;
        var samples = new SurfaceVertexSample[sampleEdge * sampleEdge];
        var borderCount = (2 * (segmentCount + 3)) + (2 * (segmentCount + 1));
        var borderSamples = new SurfaceVertexSample[borderCount];

        var haloWidth = segmentCount + 3;
        var haloHeight = segmentCount + 3;
        var gridOutput = new SurfaceSample[haloWidth * haloHeight];
        var gridRequest = new SurfaceGridSampleRequest(
            planet.PlanetId,
            coordinate.FaceId,
            OriginU: -1d + ((baseGlobalU - 1) * step),
            OriginV: -1d + ((baseGlobalV - 1) * step),
            StepU: step,
            StepV: step,
            Width: haloWidth,
            Height: haloHeight,
            IncludeSlope: false);

        surfaceProvider.SampleGrid(
            gridRequest,
            gridOutput,
            new SurfaceGridSampleOptions(
                CancellationToken: cancellationToken,
                BakeSlope: true,
                SpacingMeters: spacingMeters));

        for (var gridZ = 0; gridZ <= segmentCount; gridZ++)
        {
            var rowIndex = gridZ * sampleEdge;
            for (var gridX = 0; gridX <= segmentCount; gridX++)
            {
                samples[rowIndex + gridX] = ToVertexSample(
                    coordinate.FaceId,
                    gridOutput,
                    haloWidth,
                    baseGlobalU,
                    baseGlobalV,
                    step,
                    gridX,
                    gridZ);
            }
        }

        var borderIndex = 0;
        for (var gridX = -1; gridX <= segmentCount + 1; gridX++)
        {
            borderSamples[borderIndex++] = ToVertexSample(coordinate.FaceId, gridOutput, haloWidth, baseGlobalU, baseGlobalV, step, gridX, -1);
            borderSamples[borderIndex++] = ToVertexSample(coordinate.FaceId, gridOutput, haloWidth, baseGlobalU, baseGlobalV, step, gridX, segmentCount + 1);
        }

        for (var gridZ = 0; gridZ <= segmentCount; gridZ++)
        {
            borderSamples[borderIndex++] = ToVertexSample(coordinate.FaceId, gridOutput, haloWidth, baseGlobalU, baseGlobalV, step, -1, gridZ);
            borderSamples[borderIndex++] = ToVertexSample(coordinate.FaceId, gridOutput, haloWidth, baseGlobalU, baseGlobalV, step, segmentCount + 1, gridZ);
        }

        var originAddress = samples[0].SurfaceAddress with { ElevationMeters = 0d };

        var chunkData = new SurfaceChunkData(
            planet.PlanetId,
            coordinate,
            segmentCount,
            chunkSize,
            originAddress,
            samples,
            borderSamples,
            ForestTrees: []);

        if (includeForestTrees && ForestTreePlacement.ChunkMayContainForest(chunkData.Samples))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var forestTrees = ForestTreePlacement.GenerateForChunk(
                planet,
                coordinate,
                chunkData,
                chunkAddressing,
                surfaceProvider);
            chunkData = chunkData with { ForestTrees = forestTrees };
        }

        return chunkData;
    }

    private static SurfaceVertexSample ToVertexSample(
        CubeSphereFaceId faceId,
        SurfaceSample[] gridOutput,
        int haloWidth,
        long baseGlobalU,
        long baseGlobalV,
        double step,
        int gridX,
        int gridZ)
    {
        var haloX = gridX + 1;
        var haloZ = gridZ + 1;
        var surfaceSample = gridOutput[(haloZ * haloWidth) + haloX];
        var sampleU = -1d + ((baseGlobalU + gridX) * step);
        var sampleV = -1d + ((baseGlobalV + gridZ) * step);
        var surfaceAddress = new CubeSphereSurfaceAddress(faceId, sampleU, sampleV, surfaceSample.HeightMeters);
        return new SurfaceVertexSample(gridX, gridZ, surfaceAddress, surfaceSample);
    }
}

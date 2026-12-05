using global::Godot;
using GfxCoords = MineIT.Godot.GraphicsEngine.World.Coordinates;
using SurfaceTangentFrame = MineIT.Godot.GraphicsEngine.World.Coordinates.SurfaceTangentFrame;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Planet.Archetypes;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Planet.Types;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Chunks;
using MineIT.WorldGeneration.Terrain.Debug;
using MineIT.WorldGeneration.Terrain.Decoration.Forest;
using MineIT.WorldGeneration.Terrain.Decoration.Interpolation;
using MineIT.WorldGeneration.Terrain.Features.Basins;
using MineIT.WorldGeneration.Terrain.Features.Mountains;
using MineIT.WorldGeneration.Terrain.Features.Shared;
using MineIT.WorldGeneration.Terrain.Height;
using MineIT.WorldGeneration.Terrain.Hydrology;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.Godot.GraphicsEngine.Rendering.Terrain;

public static class SurfaceChunkMeshFactory
{
    private const double UnderwaterDepthThresholdMeters = GraphicsEngineTuning.Rendering.UnderwaterDepthThresholdMeters;

    public sealed record TerrainGeometry(TerrainSurfaceVertex[] Vertices, int[] Indices);

    /// <summary>Builds managed geometry only. The original shared edge samples drive normals.</summary>
    public static TerrainGeometry BuildGeometry(SurfaceChunkData chunkData,
        CubeSphereSurfaceAddress chunkCenterAddress, double planetRadiusMeters,
        float uvTiling, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(chunkData);
        var segmentCount = chunkData.Resolution;
        if (segmentCount < 1)
            throw new ArgumentOutOfRangeException(nameof(chunkData));
        var safeUvTiling = MathF.Max(uvTiling, 0.01f);
        var chunkCenterWorldPosition = CubeSphereProjection.ToPlanetPosition(chunkCenterAddress, planetRadiusMeters);
        var chunkFrame = SurfaceTangentFrame.Create(chunkCenterAddress, planetRadiusMeters);
        var stride = segmentCount + 1;
        var sampleSpacing = (float)(chunkData.ChunkSizeMeters / segmentCount);
        var grid = BuildSampleGrid(chunkData.Samples, stride);
        var neighbors = BuildNeighborLookup(chunkData.Samples, chunkData.BorderSamples);
        var builder = new TerrainMeshBuilder(neighbors, safeUvTiling);
        for (var z = 0; z < segmentCount; z++)
            for (var x = 0; x < segmentCount; x++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                AddQuadTriangles(builder, grid, stride, x, z, segmentCount, safeUvTiling,
                    chunkFrame, chunkCenterWorldPosition, planetRadiusMeters, sampleSpacing);
            }
        return new TerrainGeometry(builder.Vertices.ToArray(), builder.Indices.ToArray());
    }

    public static MeshInstance3D CreateTerrainEntity(SurfaceChunkData chunkData,
        CubeSphereSurfaceAddress chunkCenterAddress, SurfaceTangentFrame renderFrame,
        double planetRadiusMeters, Material terrainMaterial, float uvTiling)
    {
        ArgumentNullException.ThrowIfNull(terrainMaterial);
        var coordinate = chunkData.Coordinate;
        var entity = new MeshInstance3D
        {
            Name = $"SurfaceChunk_{coordinate.FaceId}_{coordinate.X}_{coordinate.Y}",
            Mesh = TerrainMeshUpload.Upload(BuildGeometry(chunkData, chunkCenterAddress,
                planetRadiusMeters, uvTiling)),
            MaterialOverride = terrainMaterial,
        };
        ApplyChunkTransform(entity, SurfaceTangentFrame.Create(chunkCenterAddress, planetRadiusMeters),
            CubeSphereProjection.ToPlanetPosition(chunkCenterAddress, planetRadiusMeters), renderFrame, planetRadiusMeters);
        return entity;
    }

    public static void ApplyChunkTransform(Node3D entity, SurfaceTangentFrame chunkFrame,
        Vector3D chunkCenterWorldPosition, SurfaceTangentFrame renderFrame, double planetRadiusMeters)
    {
        var anchor = CubeSphereProjection.ToPlanetPosition(renderFrame.Anchor, planetRadiusMeters);
        entity.Transform = new Transform3D(ComputeFrameRotation(chunkFrame, renderFrame),
            renderFrame.ToLocalRenderPosition(chunkCenterWorldPosition, anchor));
    }

    public static int GetVertexCount(SurfaceChunkData chunkData)
    {
        return chunkData.Samples.Count;
    }

    public static Vector3 ComputeVertexLocalNormal(
        SurfaceChunkData chunkData,
        CubeSphereSurfaceAddress chunkCenterAddress,
        double planetRadiusMeters,
        int gridX,
        int gridZ)
    {
        var segmentCount = Math.Max(chunkData.Resolution, 1);
        var sampleSpacing = (float)(chunkData.ChunkSizeMeters / segmentCount);
        var chunkCenterWorldPosition = CubeSphereProjection.ToPlanetPosition(chunkCenterAddress, planetRadiusMeters);
        var chunkFrame = SurfaceTangentFrame.Create(chunkCenterAddress, planetRadiusMeters);
        var neighborLookup = BuildNeighborLookup(chunkData.Samples, chunkData.BorderSamples);

        if (!neighborLookup.TryGetValue((gridX, gridZ), out var center))
            throw new ArgumentException($"Chunk has no sample at grid ({gridX}, {gridZ}).");

        return SampleNormal(neighborLookup, center, sampleSpacing, chunkFrame, chunkCenterWorldPosition, planetRadiusMeters);
    }

    public static bool IsUnderwater(SurfaceVertexSample sample)
    {
        return sample.SurfaceSample.WaterDepthMeters > UnderwaterDepthThresholdMeters;
    }

    public static bool IsFullyUnderwaterTriangle(
        SurfaceVertexSample a,
        SurfaceVertexSample b,
        SurfaceVertexSample c)
    {
        return IsUnderwater(a) && IsUnderwater(b) && IsUnderwater(c);
    }

    private static void AddQuadTriangles(
        TerrainMeshBuilder builder,
        SurfaceVertexSample[,] sampleGrid,
        int stride,
        int x,
        int z,
        int segmentCount,
        float uvTiling,
        SurfaceTangentFrame chunkFrame,
        Vector3D chunkCenterWorldPosition,
        double planetRadiusMeters,
        float sampleSpacing)
    {
        var v00 = sampleGrid[x, z];
        var v10 = sampleGrid[x + 1, z];
        var v01 = sampleGrid[x, z + 1];
        var v11 = sampleGrid[x + 1, z + 1];

        AddTriangle(builder, v00, v10, v01, segmentCount, uvTiling, chunkFrame, chunkCenterWorldPosition, planetRadiusMeters, sampleSpacing);
        AddTriangle(builder, v10, v11, v01, segmentCount, uvTiling, chunkFrame, chunkCenterWorldPosition, planetRadiusMeters, sampleSpacing);
    }

    private static void AddTriangle(
        TerrainMeshBuilder builder,
        SurfaceVertexSample a,
        SurfaceVertexSample b,
        SurfaceVertexSample c,
        int segmentCount,
        float uvTiling,
        SurfaceTangentFrame chunkFrame,
        Vector3D chunkCenterWorldPosition,
        double planetRadiusMeters,
        float sampleSpacing)
    {
        var ia = builder.AddVertex(a, segmentCount, uvTiling, chunkFrame, chunkCenterWorldPosition, planetRadiusMeters, sampleSpacing);
        var ib = builder.AddVertex(b, segmentCount, uvTiling, chunkFrame, chunkCenterWorldPosition, planetRadiusMeters, sampleSpacing);
        var ic = builder.AddVertex(c, segmentCount, uvTiling, chunkFrame, chunkCenterWorldPosition, planetRadiusMeters, sampleSpacing);
        // Godot front faces are clockwise. Orient each triangle against its outward normal.
        var va = builder.Vertices[ia];
        var vb = builder.Vertices[ib];
        var vc = builder.Vertices[ic];
        var cross = (vb.Position - va.Position).Cross(vc.Position - va.Position);
        var outward = va.Normal + vb.Normal + vc.Normal;
        builder.Indices.Add(ia);
        builder.Indices.Add(cross.Dot(outward) > 0f ? ic : ib);
        builder.Indices.Add(cross.Dot(outward) > 0f ? ib : ic);
    }

    private static SurfaceVertexSample[,] BuildSampleGrid(IReadOnlyList<SurfaceVertexSample> samples, int stride)
    {
        var grid = new SurfaceVertexSample[stride, stride];
        foreach (var sample in samples)
            grid[sample.GridX, sample.GridZ] = sample;

        return grid;
    }

    private static Dictionary<(int GridX, int GridZ), SurfaceVertexSample> BuildNeighborLookup(
        IReadOnlyList<SurfaceVertexSample> samples,
        IReadOnlyList<SurfaceVertexSample> borderSamples)
    {
        var lookup = new Dictionary<(int GridX, int GridZ), SurfaceVertexSample>(samples.Count + borderSamples.Count);
        foreach (var sample in samples)
            lookup[(sample.GridX, sample.GridZ)] = sample;
        foreach (var sample in borderSamples)
            lookup[(sample.GridX, sample.GridZ)] = sample;

        return lookup;
    }

    private static Basis ComputeFrameRotation(SurfaceTangentFrame chunkFrame, SurfaceTangentFrame sceneFrame)
    {
        Vector3 Project(Vector3D axis) => new((float)Vector3D.Dot(sceneFrame.East, axis),
            (float)Vector3D.Dot(sceneFrame.Up, axis), (float)Vector3D.Dot(sceneFrame.North, axis));
        return new Basis(Project(chunkFrame.East), Project(chunkFrame.Up), Project(chunkFrame.North));
    }

    private static Vector3 SampleNormal(
        Dictionary<(int GridX, int GridZ), SurfaceVertexSample> neighborLookup,
        SurfaceVertexSample center,
        float sampleSpacing,
        SurfaceTangentFrame localFrame,
        Vector3D frameOriginWorldPosition,
        double planetRadiusMeters)
    {
        var safeSpacing = MathF.Max(sampleSpacing, 1f);
        var centerLocal = localFrame.ToLocalRenderPosition(
            CubeSphereProjection.ToPlanetPosition(center.SurfaceAddress, planetRadiusMeters),
            frameOriginWorldPosition);

        var leftLocal = NeighborLocal(neighborLookup, center.GridX - 1, center.GridZ, centerLocal, localFrame, frameOriginWorldPosition, planetRadiusMeters);
        var rightLocal = NeighborLocal(neighborLookup, center.GridX + 1, center.GridZ, centerLocal, localFrame, frameOriginWorldPosition, planetRadiusMeters);
        var downLocal = NeighborLocal(neighborLookup, center.GridX, center.GridZ - 1, centerLocal, localFrame, frameOriginWorldPosition, planetRadiusMeters);
        var upLocal = NeighborLocal(neighborLookup, center.GridX, center.GridZ + 1, centerLocal, localFrame, frameOriginWorldPosition, planetRadiusMeters);

        return new Vector3(
            leftLocal.Y - rightLocal.Y,
            2f * safeSpacing,
            downLocal.Y - upLocal.Y).Normalized();
    }

    private static Vector3 NeighborLocal(
        Dictionary<(int GridX, int GridZ), SurfaceVertexSample> neighborLookup,
        int gridX,
        int gridZ,
        Vector3 fallback,
        SurfaceTangentFrame localFrame,
        Vector3D frameOriginWorldPosition,
        double planetRadiusMeters)
    {
        if (!neighborLookup.TryGetValue((gridX, gridZ), out var sample))
            return fallback;

        return localFrame.ToLocalRenderPosition(
            CubeSphereProjection.ToPlanetPosition(sample.SurfaceAddress, planetRadiusMeters),
            frameOriginWorldPosition);
    }

    private sealed class TerrainMeshBuilder
    {
        private readonly Dictionary<(int GridX, int GridZ), SurfaceVertexSample> _neighborLookup;
        private readonly float _uvTiling;

        public TerrainMeshBuilder(
            Dictionary<(int GridX, int GridZ), SurfaceVertexSample> neighborLookup,
            float uvTiling)
        {
            _neighborLookup = neighborLookup;
            _uvTiling = uvTiling;
        }

        public List<TerrainSurfaceVertex> Vertices { get; } = [];

        public List<int> Indices { get; } = [];

        private readonly Dictionary<(int GridX, int GridZ), int> _vertexLookup = [];

        public int AddVertex(
            SurfaceVertexSample vertexSample,
            int segmentCount,
            float uvTiling,
            SurfaceTangentFrame chunkFrame,
            Vector3D chunkCenterWorldPosition,
            double planetRadiusMeters,
            float sampleSpacing)
        {
            var key = (vertexSample.GridX, vertexSample.GridZ);
            if (_vertexLookup.TryGetValue(key, out var existing))
                return existing;

            var chunkU = vertexSample.GridX / (float)segmentCount;
            var chunkV = vertexSample.GridZ / (float)segmentCount;
            var worldPosition = CubeSphereProjection.ToPlanetPosition(vertexSample.SurfaceAddress, planetRadiusMeters);
            var vertexPosition = chunkFrame.ToLocalRenderPosition(worldPosition, chunkCenterWorldPosition);
            var normal = SampleNormal(_neighborLookup, vertexSample, sampleSpacing, chunkFrame, chunkCenterWorldPosition, planetRadiusMeters);
            var sample = vertexSample.SurfaceSample;
            var packed = TerrainClimateBiomeBlendWeightPacking.Pack(sample);

            var index = Vertices.Count;

            // TexCoord3/4 double as CPU-baked diagnostic color in diagnostic render mode
            // (see TerrainDiagnosticVertexColorComputeColor). Biome weights occupy them otherwise.
            var biomeWetlandDesert = packed.WetlandDesert;
            var biomeIceFieldCryogenic = packed.IceFieldCryogenic;

            Vertices.Add(new TerrainSurfaceVertex
            {
                Position = vertexPosition,
                Normal = normal,
                TextureCoordinate = new Vector2(chunkU * uvTiling, chunkV * uvTiling),
                BiomeBarrenRockForest = packed.BarrenRockForest,
                MaskSlopeSnow = new Vector2(packed.SlopeFactor, packed.SnowFactor),
                BiomeWetlandDesert = biomeWetlandDesert,
                BiomeIceFieldCryogenic = biomeIceFieldCryogenic,
                BiomeVolcanicLava = packed.VolcanicLava,
                BiomeAshToxic = packed.AshToxic,
                BiomeSnowTundra = packed.SnowTundra,
                BiomeGrasslandRockyOutcrop = packed.GrasslandRockyOutcrop,
                MaskBeach = new Vector2(packed.BeachOverlayFactor, packed.BeachBiomeWeight),
            });
            _vertexLookup[key] = index;
            return index;
        }
    }
}

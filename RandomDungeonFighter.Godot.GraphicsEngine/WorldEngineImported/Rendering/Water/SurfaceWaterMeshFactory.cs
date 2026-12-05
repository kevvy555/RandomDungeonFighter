using global::Godot;
using MineIT.Godot.GraphicsEngine.Rendering.Terrain;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Chunks;
using MineIT.WorldGeneration.Terrain.Hydrology;
using MineIT.WorldGeneration.Terrain.Sampling;
using SurfaceTangentFrame = MineIT.Godot.GraphicsEngine.World.Coordinates.SurfaceTangentFrame;

namespace MineIT.Godot.GraphicsEngine.Rendering.Water;

/// <summary>
/// Builds water geometry exclusively from authoritative sampled body membership.
/// Graphics may interpolate a shoreline between samples, but it never spreads water by height.
/// </summary>
public static class SurfaceWaterMeshFactory
{
    private const float WaterTextureTileMeters = 32f;
    private const float MinimumClipDistanceMeters = 0.001f;

    public static SurfaceWaterMeshPlan BuildMeshPlan(
        SurfaceChunkData chunkData,
        CubeSphereSurfaceAddress chunkCenterAddress,
        double planetRadiusMeters)
    {
        ArgumentNullException.ThrowIfNull(chunkData);
        if (chunkData.Resolution < 1)
            throw new ArgumentOutOfRangeException(nameof(chunkData), "Water mesh planning requires a positive chunk resolution.");
        if (!double.IsFinite(planetRadiusMeters) || planetRadiusMeters <= 0d)
            throw new ArgumentOutOfRangeException(nameof(planetRadiusMeters));

        var bodies = DiscoverBodies(chunkData.Samples);
        if (bodies.Count == 0)
            return SurfaceWaterMeshPlan.Empty;

        var stride = chunkData.Resolution + 1;
        var sampleGrid = BuildSampleGrid(chunkData.Samples, stride);
        var chunkCenterWorldPosition = CubeSphereProjection.ToPlanetPosition(chunkCenterAddress, planetRadiusMeters);
        var chunkFrame = SurfaceTangentFrame.Create(chunkCenterAddress, planetRadiusMeters);
        var sections = new List<SurfaceWaterMeshSection>(bodies.Count);

        foreach (var body in bodies)
        {
            var vertices = new List<SurfaceWaterVertex>();
            var indices = new List<int>();
            var polygon = new List<SurfaceWaterContourClipper.ContourVertex>(4);
            var cornerLocal = new Vector3[3];
            var signedMembershipDepth = new float[3];
            var triangleSamples = new SurfaceVertexSample[3];

            for (var z = 0; z < chunkData.Resolution; z++)
            {
                for (var x = 0; x < chunkData.Resolution; x++)
                {
                    // Match terrain topology: SW-SE-NW, then SE-NE-NW.
                    triangleSamples[0] = sampleGrid[x, z];
                    triangleSamples[1] = sampleGrid[x + 1, z];
                    triangleSamples[2] = sampleGrid[x, z + 1];
                    AppendTriangle(
                        body,
                        triangleSamples,
                        planetRadiusMeters,
                        chunkFrame,
                        chunkCenterWorldPosition,
                        cornerLocal,
                        signedMembershipDepth,
                        polygon,
                        vertices,
                        indices);

                    triangleSamples[0] = sampleGrid[x + 1, z];
                    triangleSamples[1] = sampleGrid[x + 1, z + 1];
                    triangleSamples[2] = sampleGrid[x, z + 1];
                    AppendTriangle(
                        body,
                        triangleSamples,
                        planetRadiusMeters,
                        chunkFrame,
                        chunkCenterWorldPosition,
                        cornerLocal,
                        signedMembershipDepth,
                        polygon,
                        vertices,
                        indices);
                }
            }

            if (indices.Count == 0)
                continue;

            sections.Add(new SurfaceWaterMeshSection(
                body.BodyId,
                body.MaterialKey,
                body.WaterLevelMeters,
                vertices.ToArray(),
                indices.ToArray()));
        }

        return sections.Count == 0 ? SurfaceWaterMeshPlan.Empty : new SurfaceWaterMeshPlan(sections.ToArray());
    }

    public static MeshInstance3D? TryCreateWaterEntity(SurfaceChunkData chunkData,
        CubeSphereSurfaceAddress chunkCenterAddress, SurfaceTangentFrame renderFrame,
        double planetRadiusMeters, Func<SurfaceWaterMaterialKey, Material> materialResolver)
    {
        ArgumentNullException.ThrowIfNull(materialResolver);
        var plan = BuildMeshPlan(chunkData, chunkCenterAddress, planetRadiusMeters);
        return CreateWaterEntity(chunkData.Coordinate,plan,chunkCenterAddress,renderFrame,planetRadiusMeters,materialResolver);
    }

    public static MeshInstance3D? CreateWaterEntity(CubeSphereChunkCoordinate coordinate, SurfaceWaterMeshPlan plan,
        CubeSphereSurfaceAddress chunkCenterAddress, SurfaceTangentFrame renderFrame,
        double planetRadiusMeters, Func<SurfaceWaterMaterialKey, Material> materialResolver)
    {
        ArgumentNullException.ThrowIfNull(materialResolver);
        if (plan.IsEmpty)
            return null;
        var mesh = new ArrayMesh();
        foreach (var key in plan.MaterialKeys)
        {
            var batch = BuildMaterialBatch(plan.Sections, key);
            if (batch.Indices.Count == 0)
                continue;
            AddSurface(mesh, batch);
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, materialResolver(key)
                ?? throw new InvalidOperationException($"No surface-water material was resolved for {key}."));
        }
        var entity = new MeshInstance3D
        {
            Name = $"SurfaceWater_{coordinate.FaceId}_{coordinate.X}_{coordinate.Y}",
            Mesh = mesh,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        SurfaceChunkMeshFactory.ApplyChunkTransform(entity,
            SurfaceTangentFrame.Create(chunkCenterAddress, planetRadiusMeters),
            CubeSphereProjection.ToPlanetPosition(chunkCenterAddress, planetRadiusMeters),
            renderFrame, planetRadiusMeters);
        return entity;
    }

    public static bool ChunkContainsRenderableWater(SurfaceChunkData chunkData)
    {
        ArgumentNullException.ThrowIfNull(chunkData);
        return DiscoverBodies(chunkData.Samples).Count > 0;
    }

    public static bool ChunkContainsWater(SurfaceChunkData chunkData) =>
        ChunkContainsRenderableWater(chunkData);

    public static IReadOnlyList<SurfaceWaterMaterialKey> GetMaterialKeys(SurfaceChunkData chunkData)
    {
        ArgumentNullException.ThrowIfNull(chunkData);
        return DiscoverBodies(chunkData.Samples)
            .Select(body => body.MaterialKey)
            .Distinct()
            .OrderBy(key => key.WaterBodyKind)
            .ThenBy(key => key.LiquidKind)
            .ToArray();
    }

    private static void AppendTriangle(
        BodyDescriptor body,
        IReadOnlyList<SurfaceVertexSample> triangleSamples,
        double planetRadiusMeters,
        SurfaceTangentFrame chunkFrame,
        Vector3D chunkCenterWorldPosition,
        Vector3[] cornerLocal,
        float[] signedMembershipDepth,
        List<SurfaceWaterContourClipper.ContourVertex> polygon,
        List<SurfaceWaterVertex> vertices,
        List<int> indices)
    {
        var anyMember = false;
        for (var i = 0; i < triangleSamples.Count; i++)
        {
            var vertexSample = triangleSamples[i];
            var sample = vertexSample.SurfaceSample;
            var isMember = IsMember(sample, body);
            anyMember |= isMember;

            var physicalDepth = body.WaterLevelMeters - sample.HeightMeters;
            if (isMember && physicalDepth <= 0d)
            {
                throw new InvalidOperationException(
                    "A renderable surface-water member must have its canonical level above final ground.");
            }

            var clipDistance = Math.Max(Math.Abs(physicalDepth), MinimumClipDistanceMeters);
            signedMembershipDepth[i] = (float)(isMember ? clipDistance : -clipDistance);

            var waterAddress = vertexSample.SurfaceAddress with { ElevationMeters = body.WaterLevelMeters };
            var worldPosition = CubeSphereProjection.ToPlanetPosition(waterAddress, planetRadiusMeters);
            cornerLocal[i] = chunkFrame.ToLocalRenderPosition(worldPosition, chunkCenterWorldPosition);
        }

        if (!anyMember)
            return;

        SurfaceWaterContourClipper.ClipTriangle(cornerLocal, signedMembershipDepth, polygon);
        if (polygon.Count < 3)
            return;

        var vertexBase = vertices.Count;
        foreach (var point in polygon)
        {
            var localPosition = new Vector3(point.X, point.Y, point.Z);
            var uv = new Vector2(
                localPosition.X / WaterTextureTileMeters,
                localPosition.Z / WaterTextureTileMeters);
            vertices.Add(new SurfaceWaterVertex(
                localPosition,
                Vector3.Up,
                uv,
                SurfaceWaterContourClipper.ShoreFadeFromDepth(point.DepthMeters)));
        }

        SurfaceWaterContourClipper.AppendFanTriangles(polygon.Count, vertexBase, indices);
    }

    private static List<BodyDescriptor> DiscoverBodies(IReadOnlyList<SurfaceVertexSample> samples)
    {
        var bodies = new List<BodyDescriptor>();
        var bodyById = new Dictionary<SurfaceWaterBodyId, BodyDescriptor>();

        foreach (var vertexSample in samples)
        {
            var sample = vertexSample.SurfaceSample;
            if (!IsRenderableWaterSample(sample))
                continue;

            ValidateRenderableSample(sample);
            var materialKey = new SurfaceWaterMaterialKey(sample.WaterBodyKind, sample.LiquidKind);

            if (sample.WaterBodyId.IsNone)
            {
                var ocean = bodies.FirstOrDefault(body =>
                    body.BodyId.IsNone
                    && body.MaterialKey == materialKey
                    && LevelsMatch(body.WaterLevelMeters, sample.WaterLevelMeters));
                if (ocean is null)
                {
                    bodies.Add(new BodyDescriptor(sample.WaterBodyId, materialKey, sample.WaterLevelMeters));
                }

                continue;
            }

            if (!bodyById.TryGetValue(sample.WaterBodyId, out var body))
            {
                body = new BodyDescriptor(sample.WaterBodyId, materialKey, sample.WaterLevelMeters);
                bodyById.Add(sample.WaterBodyId, body);
                bodies.Add(body);
                continue;
            }

            if (body.MaterialKey != materialKey)
            {
                throw new InvalidOperationException(
                    "One SurfaceWaterBodyId reported conflicting water-body or liquid kinds within a chunk.");
            }

            if (!LevelsMatch(body.WaterLevelMeters, sample.WaterLevelMeters))
            {
                throw new InvalidOperationException(
                    "One SurfaceWaterBodyId reported conflicting canonical water levels within a chunk: "
                    + $"{body.WaterLevelMeters:R} m and {sample.WaterLevelMeters:R} m at sample "
                    + $"({vertexSample.GridX}, {vertexSample.GridZ}).");
            }
        }

        return bodies;
    }

    private static void ValidateRenderableSample(SurfaceSample sample)
    {
        if (!double.IsFinite(sample.HeightMeters)
            || !double.IsFinite(sample.WaterLevelMeters)
            || !double.IsFinite(sample.WaterDepthMeters))
        {
            throw new InvalidOperationException("Renderable surface-water samples must contain finite heights and depths.");
        }

        if (sample.WaterBodyKind == SurfaceWaterBodyKind.None)
            throw new InvalidOperationException("Renderable surface water must declare a water-body kind.");

        if (sample.WaterBodyKind != SurfaceWaterBodyKind.Ocean && sample.WaterBodyId.IsNone)
        {
            throw new InvalidOperationException(
                "Renderable non-ocean surface water must carry an authoritative SurfaceWaterBodyId.");
        }
    }

    private static bool IsMember(SurfaceSample sample, BodyDescriptor body)
    {
        if (!IsRenderableWaterSample(sample))
            return false;

        if (body.BodyId.IsNone)
        {
            return sample.WaterBodyId.IsNone
                && sample.WaterBodyKind == SurfaceWaterBodyKind.Ocean
                && new SurfaceWaterMaterialKey(sample.WaterBodyKind, sample.LiquidKind) == body.MaterialKey
                && LevelsMatch(sample.WaterLevelMeters, body.WaterLevelMeters);
        }

        return sample.WaterBodyId == body.BodyId;
    }

    private static bool IsRenderableWaterSample(SurfaceSample sample) =>
        sample.WaterDepthMeters > 0d && SurfaceLiquidResolver.IsRenderableLiquid(sample.LiquidKind);

    private static bool LevelsMatch(double left, double right) =>
        Math.Abs(left - right) <= SurfaceWaterContourClipper.WaterLevelMatchEpsilonMeters;

    private static SurfaceVertexSample[,] BuildSampleGrid(
        IReadOnlyList<SurfaceVertexSample> samples,
        int stride)
    {
        var sampleGrid = new SurfaceVertexSample[stride, stride];
        var populated = new bool[stride, stride];
        foreach (var sample in samples)
        {
            if (sample.GridX < 0 || sample.GridZ < 0 || sample.GridX >= stride || sample.GridZ >= stride)
                continue;

            sampleGrid[sample.GridX, sample.GridZ] = sample;
            populated[sample.GridX, sample.GridZ] = true;
        }

        for (var z = 0; z < stride; z++)
        {
            for (var x = 0; x < stride; x++)
            {
                if (!populated[x, z])
                    throw new InvalidOperationException($"Missing surface vertex sample at ({x}, {z}).");
            }
        }

        return sampleGrid;
    }

    private static MaterialBatch BuildMaterialBatch(
        IReadOnlyList<SurfaceWaterMeshSection> sections,
        SurfaceWaterMaterialKey materialKey)
    {
        var vertices = new List<SurfaceWaterVertex>();
        var indices = new List<int>();
        foreach (var section in sections)
        {
            if (section.MaterialKey != materialKey)
                continue;

            var vertexOffset = vertices.Count;
            vertices.AddRange(section.Vertices);
            foreach (var index in section.Indices)
                indices.Add(vertexOffset + index);
        }

        return new MaterialBatch(vertices, indices);
    }

    private static void AddSurface(ArrayMesh mesh, MaterialBatch batch)
    {
        var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = batch.Vertices.Select(v => v.Position).ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = batch.Vertices.Select(v => v.Normal).ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = batch.Vertices.Select(v => v.TextureCoordinate).ToArray();
        arrays[(int)Mesh.ArrayType.TexUV2] = batch.Vertices.Select(v => v.ShoreFade).ToArray();
        var indices = batch.Indices.ToArray();
        for (var i = 0; i < indices.Length; i += 3)
        {
            var a = batch.Vertices[indices[i]].Position;
            var b = batch.Vertices[indices[i + 1]].Position;
            var c = batch.Vertices[indices[i + 2]].Position;
            if ((b - a).Cross(c - a).Y > 0)
                (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
        }
        arrays[(int)Mesh.ArrayType.Index] = indices;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
    }

    private sealed record BodyDescriptor(
        SurfaceWaterBodyId BodyId,
        SurfaceWaterMaterialKey MaterialKey,
        double WaterLevelMeters);

    private sealed record MaterialBatch(
        List<SurfaceWaterVertex> Vertices,
        List<int> Indices);
}

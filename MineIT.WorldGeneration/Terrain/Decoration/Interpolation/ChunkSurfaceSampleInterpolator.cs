using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Terrain.Features.Shared;
using MineIT.WorldGeneration.Terrain.Height;

namespace MineIT.WorldGeneration.Terrain.Decoration.Interpolation;

internal static class ChunkSurfaceSampleInterpolator
{
    private readonly record struct GridFraction(
        int X0,
        int Z0,
        int X1,
        int Z1,
        double Tx,
        double Tz);

    public static Vector3D InterpolateChunkLocalPosition(
        SurfaceChunkData chunkData,
        CubeSphereChunkAddressing chunkAddressing,
        CubeSphereChunkCoordinate chunkCoordinate,
        double localXMeters,
        double localZMeters,
        double planetRadiusMeters)
    {
        var chunkCenterAddress = chunkAddressing.GetChunkCenterAddress(chunkCoordinate, 0d);
        var chunkCenterWorld = CubeSphereProjection.ToPlanetPosition(chunkCenterAddress, planetRadiusMeters);
        var (east, up, north) = SurfaceTangentBasis.Compute(chunkCenterAddress);

        var grid = ResolveGridFraction(chunkData, chunkAddressing, chunkCoordinate, localXMeters, localZMeters, planetRadiusMeters);
        var p00 = ToChunkLocal(GetVertexSample(chunkData, grid.X0, grid.Z0), chunkCenterWorld, east, up, north, planetRadiusMeters);
        var p10 = ToChunkLocal(GetVertexSample(chunkData, grid.X1, grid.Z0), chunkCenterWorld, east, up, north, planetRadiusMeters);
        var p01 = ToChunkLocal(GetVertexSample(chunkData, grid.X0, grid.Z1), chunkCenterWorld, east, up, north, planetRadiusMeters);
        var p11 = ToChunkLocal(GetVertexSample(chunkData, grid.X1, grid.Z1), chunkCenterWorld, east, up, north, planetRadiusMeters);

        return new Vector3D(
            Bilinear(p00.X, p10.X, p01.X, p11.X, grid.Tx, grid.Tz),
            Bilinear(p00.Y, p10.Y, p01.Y, p11.Y, grid.Tx, grid.Tz),
            Bilinear(p00.Z, p10.Z, p01.Z, p11.Z, grid.Tx, grid.Tz));
    }

    public static SurfaceSample BuildPlacementSample(
        PlanetDefinition planet,
        SurfaceChunkData chunkData,
        CubeSphereChunkAddressing chunkAddressing,
        CubeSphereChunkCoordinate chunkCoordinate,
        double localXMeters,
        double localZMeters,
        double planetRadiusMeters)
    {
        var grid = ResolveGridFraction(chunkData, chunkAddressing, chunkCoordinate, localXMeters, localZMeters, planetRadiusMeters);
        var v00 = GetVertexSample(chunkData, grid.X0, grid.Z0);
        var v10 = GetVertexSample(chunkData, grid.X1, grid.Z0);
        var v01 = GetVertexSample(chunkData, grid.X0, grid.Z1);
        var v11 = GetVertexSample(chunkData, grid.X1, grid.Z1);

        var dominant = PickDominantVertex(v00, v10, v01, v11, grid.Tx, grid.Tz);
        var landform = dominant.SurfaceSample.Landform;
        var baseSample = dominant.SurfaceSample with { Landform = landform };

        var height = Bilinear(
            v00.SurfaceSample.HeightMeters,
            v10.SurfaceSample.HeightMeters,
            v01.SurfaceSample.HeightMeters,
            v11.SurfaceSample.HeightMeters,
            grid.Tx,
            grid.Tz);
        var waterDepth = Bilinear(
            v00.SurfaceSample.WaterDepthMeters,
            v10.SurfaceSample.WaterDepthMeters,
            v01.SurfaceSample.WaterDepthMeters,
            v11.SurfaceSample.WaterDepthMeters,
            grid.Tx,
            grid.Tz);
        var slope = EstimateSlope(chunkData, chunkAddressing, chunkCoordinate, localXMeters, localZMeters, planetRadiusMeters);
        var moisture = Bilinear(
            v00.SurfaceSample.Moisture,
            v10.SurfaceSample.Moisture,
            v01.SurfaceSample.Moisture,
            v11.SurfaceSample.Moisture,
            grid.Tx,
            grid.Tz);
        var waterPresence = Bilinear(
            v00.SurfaceSample.WaterPresence,
            v10.SurfaceSample.WaterPresence,
            v01.SurfaceSample.WaterPresence,
            v11.SurfaceSample.WaterPresence,
            grid.Tx,
            grid.Tz);
        var basinStrength = Bilinear(
            v00.SurfaceSample.BasinStrength,
            v10.SurfaceSample.BasinStrength,
            v01.SurfaceSample.BasinStrength,
            v11.SurfaceSample.BasinStrength,
            grid.Tx,
            grid.Tz);
        var normalizedElevation = Bilinear(
            v00.SurfaceSample.NormalizedElevation,
            v10.SurfaceSample.NormalizedElevation,
            v01.SurfaceSample.NormalizedElevation,
            v11.SurfaceSample.NormalizedElevation,
            grid.Tx,
            grid.Tz);
        var temperatureC = Bilinear(
            v00.SurfaceSample.TemperatureC,
            v10.SurfaceSample.TemperatureC,
            v01.SurfaceSample.TemperatureC,
            v11.SurfaceSample.TemperatureC,
            grid.Tx,
            grid.Tz);
        var regionalTemperatureC = Bilinear(
            v00.SurfaceSample.RegionalTemperatureC,
            v10.SurfaceSample.RegionalTemperatureC,
            v01.SurfaceSample.RegionalTemperatureC,
            v11.SurfaceSample.RegionalTemperatureC,
            grid.Tx,
            grid.Tz);

        var sample = baseSample with
        {
            HeightMeters = height,
            WaterDepthMeters = waterDepth,
            Slope = slope,
            Moisture = moisture,
            WaterPresence = waterPresence,
            BasinStrength = basinStrength,
            NormalizedElevation = normalizedElevation,
            TemperatureC = temperatureC,
            RegionalTemperatureC = regionalTemperatureC,
        };
        var mixAddress = SurfaceFeatureLocalCoordinatesConverter.ToAddress(
            new SurfaceFeatureLocalCoordinates(chunkCoordinate.FaceId, localXMeters, localZMeters),
            planetRadiusMeters,
            elevationMeters: height);
        var biome = SurfaceBiomeClassifier.Classify(
            SurfaceBiomeClassificationRequest.FromSample(planet, mixAddress, sample, height),
            baseSample.Landform);
        return sample with { Biome = biome };
    }

    /// <summary>
    /// Bilinearly interpolates vertex world positions the same way the terrain mesh
    /// interpolates between grid corners in chunk-local space.
    /// </summary>
    public static Vector3D InterpolateWorldPosition(
        SurfaceChunkData chunkData,
        CubeSphereChunkAddressing chunkAddressing,
        CubeSphereChunkCoordinate chunkCoordinate,
        double localXMeters,
        double localZMeters,
        double planetRadiusMeters)
    {
        var grid = ResolveGridFraction(chunkData, chunkAddressing, chunkCoordinate, localXMeters, localZMeters, planetRadiusMeters);
        var w00 = ToWorldPosition(GetVertexSample(chunkData, grid.X0, grid.Z0), planetRadiusMeters);
        var w10 = ToWorldPosition(GetVertexSample(chunkData, grid.X1, grid.Z0), planetRadiusMeters);
        var w01 = ToWorldPosition(GetVertexSample(chunkData, grid.X0, grid.Z1), planetRadiusMeters);
        var w11 = ToWorldPosition(GetVertexSample(chunkData, grid.X1, grid.Z1), planetRadiusMeters);

        return new Vector3D(
            Bilinear(w00.X, w10.X, w01.X, w11.X, grid.Tx, grid.Tz),
            Bilinear(w00.Y, w10.Y, w01.Y, w11.Y, grid.Tx, grid.Tz),
            Bilinear(w00.Z, w10.Z, w01.Z, w11.Z, grid.Tx, grid.Tz));
    }

    public static CubeSphereSurfaceAddress AddressFromMeshWorldPosition(Vector3D worldPosition, double planetRadiusMeters)
    {
        var magnitude = worldPosition.Length();
        if (magnitude <= 0d)
            throw new ArgumentOutOfRangeException(nameof(worldPosition), "World position must be non-zero.");

        return CubeSphereProjection.FromUnitSphere(worldPosition / magnitude, magnitude - planetRadiusMeters);
    }

    public static bool HasForestEligibilityBoundary(
        SurfaceChunkData chunkData,
        CubeSphereChunkAddressing chunkAddressing,
        CubeSphereChunkCoordinate chunkCoordinate,
        double localXMeters,
        double localZMeters,
        double planetRadiusMeters)
    {
        var grid = ResolveGridFraction(chunkData, chunkAddressing, chunkCoordinate, localXMeters, localZMeters, planetRadiusMeters);
        var v00 = GetVertexSample(chunkData, grid.X0, grid.Z0);
        var v10 = GetVertexSample(chunkData, grid.X1, grid.Z0);
        var v01 = GetVertexSample(chunkData, grid.X0, grid.Z1);
        var v11 = GetVertexSample(chunkData, grid.X1, grid.Z1);

        var forestLike00 = IsForestLike(v00.SurfaceSample);
        var forestLike10 = IsForestLike(v10.SurfaceSample);
        var forestLike01 = IsForestLike(v01.SurfaceSample);
        var forestLike11 = IsForestLike(v11.SurfaceSample);

        return forestLike00 != forestLike10
            || forestLike00 != forestLike01
            || forestLike00 != forestLike11
            || forestLike10 != forestLike01
            || forestLike10 != forestLike11
            || forestLike01 != forestLike11;
    }

    public static double InterpolateHeight(
        SurfaceChunkData chunkData,
        CubeSphereChunkAddressing chunkAddressing,
        CubeSphereChunkCoordinate chunkCoordinate,
        double localXMeters,
        double localZMeters,
        double planetRadiusMeters)
    {
        var grid = ResolveGridFraction(chunkData, chunkAddressing, chunkCoordinate, localXMeters, localZMeters, planetRadiusMeters);
        return Bilinear(
            GetHeight(chunkData, grid.X0, grid.Z0),
            GetHeight(chunkData, grid.X1, grid.Z0),
            GetHeight(chunkData, grid.X0, grid.Z1),
            GetHeight(chunkData, grid.X1, grid.Z1),
            grid.Tx,
            grid.Tz);
    }

    public static double EstimateSlope(
        SurfaceChunkData chunkData,
        CubeSphereChunkAddressing chunkAddressing,
        CubeSphereChunkCoordinate chunkCoordinate,
        double localXMeters,
        double localZMeters,
        double planetRadiusMeters)
    {
        var spacing = chunkData.ChunkSizeMeters / Math.Max(chunkData.Resolution, 1);
        var left = InterpolateHeight(chunkData, chunkAddressing, chunkCoordinate, localXMeters - spacing, localZMeters, planetRadiusMeters);
        var right = InterpolateHeight(chunkData, chunkAddressing, chunkCoordinate, localXMeters + spacing, localZMeters, planetRadiusMeters);
        var down = InterpolateHeight(chunkData, chunkAddressing, chunkCoordinate, localXMeters, localZMeters - spacing, planetRadiusMeters);
        var up = InterpolateHeight(chunkData, chunkAddressing, chunkCoordinate, localXMeters, localZMeters + spacing, planetRadiusMeters);

        return SurfaceSlopeKernel.ComputeCentralDifference(left, right, down, up, spacing);
    }

    private static Vector3D ToChunkLocal(
        SurfaceVertexSample vertex,
        Vector3D chunkCenterWorld,
        Vector3D east,
        Vector3D up,
        Vector3D north,
        double planetRadiusMeters)
    {
        var world = CubeSphereProjection.ToPlanetPosition(vertex.SurfaceAddress, planetRadiusMeters);
        var delta = world - chunkCenterWorld;
        return new Vector3D(
            Vector3D.Dot(delta, east),
            Vector3D.Dot(delta, up),
            Vector3D.Dot(delta, north));
    }

    private static Vector3D ToWorldPosition(SurfaceVertexSample vertex, double planetRadiusMeters) =>
        CubeSphereProjection.ToPlanetPosition(vertex.SurfaceAddress, planetRadiusMeters);

    private static bool IsForestLike(SurfaceSample sample) =>
        sample.Biome == SurfaceBiome.Forest || ForestTreePlacement.IsForestOrSlopeForestCandidate(sample);

    private static GridFraction ResolveGridFraction(
        SurfaceChunkData chunkData,
        CubeSphereChunkAddressing chunkAddressing,
        CubeSphereChunkCoordinate chunkCoordinate,
        double localXMeters,
        double localZMeters,
        double planetRadiusMeters)
    {
        var bounds = chunkAddressing.GetChunkUvBounds(chunkCoordinate);
        var halfEdge = SurfaceFeatureLocalCoordinatesConverter.GetFaceHalfEdgeMeters(planetRadiusMeters);
        var segmentCount = chunkData.Resolution;
        var tileSpanU = bounds.MaxU - bounds.MinU;
        var tileSpanV = bounds.MaxV - bounds.MinV;

        // Convert to face UV before subtracting chunk bounds. At earth scale, localXMeters
        // and minLocalX are both ~1e7; subtracting them directly collapses distinct cells.
        var u = localXMeters / halfEdge;
        var v = localZMeters / halfEdge;
        var uInChunk = tileSpanU > 0d ? (u - bounds.MinU) / tileSpanU : 0d;
        var vInChunk = tileSpanV > 0d ? (v - bounds.MinV) / tileSpanV : 0d;
        var gridFracX = uInChunk * segmentCount;
        var gridFracZ = vInChunk * segmentCount;
        gridFracX = Math.Clamp(gridFracX, 0d, segmentCount);
        gridFracZ = Math.Clamp(gridFracZ, 0d, segmentCount);

        var x0 = (int)Math.Floor(gridFracX);
        var z0 = (int)Math.Floor(gridFracZ);
        return new GridFraction(
            x0,
            z0,
            Math.Min(x0 + 1, segmentCount),
            Math.Min(z0 + 1, segmentCount),
            gridFracX - x0,
            gridFracZ - z0);
    }

    private static SurfaceVertexSample PickDominantVertex(
        SurfaceVertexSample v00,
        SurfaceVertexSample v10,
        SurfaceVertexSample v01,
        SurfaceVertexSample v11,
        double tx,
        double tz)
    {
        var w00 = (1d - tx) * (1d - tz);
        var w10 = tx * (1d - tz);
        var w01 = (1d - tx) * tz;
        var w11 = tx * tz;

        if (w00 >= w10 && w00 >= w01 && w00 >= w11)
            return v00;
        if (w10 >= w01 && w10 >= w11)
            return v10;
        return w01 >= w11 ? v01 : v11;
    }

    private static double Bilinear(double v00, double v10, double v01, double v11, double tx, double tz)
    {
        var v0 = v00 + ((v10 - v00) * tx);
        var v1 = v01 + ((v11 - v01) * tx);
        return v0 + ((v1 - v0) * tz);
    }

    private static SurfaceVertexSample GetVertexSample(SurfaceChunkData chunkData, int gridX, int gridZ)
    {
        var stride = chunkData.Resolution + 1;
        var index = (gridZ * stride) + gridX;
        return chunkData.Samples[index];
    }

    private static double GetHeight(SurfaceChunkData chunkData, int gridX, int gridZ) =>
        GetVertexSample(chunkData, gridX, gridZ).SurfaceSample.HeightMeters;
}

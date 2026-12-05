namespace MineIT.WorldGeneration.Coordinates.CubeSphere;

public sealed class CubeSphereChunkAddressing
{
    public CubeSphereChunkAddressing(
        double planetRadiusMeters,
        double chunkSizeMeters,
        int lodLevel = 0)
    {
        if (planetRadiusMeters <= 0d)
            throw new ArgumentOutOfRangeException(nameof(planetRadiusMeters), "Planet radius must be positive.");

        if (chunkSizeMeters <= 0d)
            throw new ArgumentOutOfRangeException(nameof(chunkSizeMeters), "Chunk size must be positive.");

        if (lodLevel < 0)
            throw new ArgumentOutOfRangeException(nameof(lodLevel), "LOD level must be non-negative.");

        PlanetRadiusMeters = planetRadiusMeters;
        ChunkSizeMeters = chunkSizeMeters;
        LodLevel = lodLevel;

        var faceEdgeMeters = Math.PI * 0.5d * planetRadiusMeters;
        TilesPerFaceEdge = Math.Max(4, (int)Math.Ceiling(faceEdgeMeters / chunkSizeMeters));
    }

    public double PlanetRadiusMeters { get; }

    public double ChunkSizeMeters { get; }

    public int LodLevel { get; }

    public int TilesPerFaceEdge { get; }

    public CubeSphereChunkCoordinate ToChunkCoordinate(CubeSphereSurfaceAddress address)
    {
        var u = Math.Clamp(address.U, -1d, 1d);
        var v = Math.Clamp(address.V, -1d, 1d);
        var tileX = (long)Math.Floor(((u + 1d) * 0.5d) * TilesPerFaceEdge);
        var tileY = (long)Math.Floor(((v + 1d) * 0.5d) * TilesPerFaceEdge);

        tileX = Math.Clamp(tileX, 0, TilesPerFaceEdge - 1);
        tileY = Math.Clamp(tileY, 0, TilesPerFaceEdge - 1);

        return new CubeSphereChunkCoordinate(address.FaceId, LodLevel, tileX, tileY);
    }

    public (double MinU, double MaxU, double MinV, double MaxV) GetChunkUvBounds(CubeSphereChunkCoordinate chunkCoordinate)
    {
        if (chunkCoordinate.LodLevel != LodLevel)
            throw new ArgumentException($"Chunk LOD {chunkCoordinate.LodLevel} does not match addressing LOD {LodLevel}.", nameof(chunkCoordinate));

        var tileSize = 2d / TilesPerFaceEdge;
        var minU = -1d + (chunkCoordinate.X * tileSize);
        var minV = -1d + (chunkCoordinate.Y * tileSize);
        return (minU, minU + tileSize, minV, minV + tileSize);
    }

    public CubeSphereSurfaceAddress GetChunkCenterAddress(CubeSphereChunkCoordinate chunkCoordinate, double elevationMeters = 0d)
    {
        var bounds = GetChunkUvBounds(chunkCoordinate);
        return new CubeSphereSurfaceAddress(
            chunkCoordinate.FaceId,
            (bounds.MinU + bounds.MaxU) * 0.5d,
            (bounds.MinV + bounds.MaxV) * 0.5d,
            elevationMeters);
    }

    public IReadOnlyList<CubeSphereChunkCoordinate> EnumerateWindow(
        CubeSphereSurfaceAddress centerAddress,
        int radius)
    {
        if (radius < 0)
            throw new ArgumentOutOfRangeException(nameof(radius), "Radius must be non-negative.");

        // Odd square: (2r+1)×(2r+1), centred on the camera chunk.
        return EnumerateWindowOffsets(centerAddress, minOffset: -radius, maxOffset: radius);
    }

    /// <summary>
    /// Loads an N×N chunk window around the camera chunk (supports even N such as 4, 8, 16).
    /// For even N the window is centred with a half-chunk bias toward -X/-Y.
    /// </summary>
    public IReadOnlyList<CubeSphereChunkCoordinate> EnumerateWindowEdge(
        CubeSphereSurfaceAddress centerAddress,
        int edgeChunks)
    {
        if (edgeChunks < 1)
            throw new ArgumentOutOfRangeException(nameof(edgeChunks), "Edge size must be at least 1.");

        var minOffset = -(edgeChunks / 2);
        var maxOffset = minOffset + edgeChunks - 1;
        return EnumerateWindowOffsets(centerAddress, minOffset, maxOffset);
    }

    private IReadOnlyList<CubeSphereChunkCoordinate> EnumerateWindowOffsets(
        CubeSphereSurfaceAddress centerAddress,
        int minOffset,
        int maxOffset)
    {
        var centerChunk = ToChunkCoordinate(centerAddress);
        var chunks = new HashSet<CubeSphereChunkCoordinate>();

        for (var offsetY = minOffset; offsetY <= maxOffset; offsetY++)
        {
            for (var offsetX = minOffset; offsetX <= maxOffset; offsetX++)
            {
                var tileX = centerChunk.X + offsetX;
                var tileY = centerChunk.Y + offsetY;

                if (tileX >= 0 && tileX < TilesPerFaceEdge && tileY >= 0 && tileY < TilesPerFaceEdge)
                {
                    chunks.Add(new CubeSphereChunkCoordinate(centerChunk.FaceId, LodLevel, tileX, tileY));
                }
                else
                {
                    var eastMeters = offsetX * ChunkSizeMeters;
                    var northMeters = offsetY * ChunkSizeMeters;
                    var sampleAddress = SurfaceAddressMath.OffsetByMeters(
                        centerAddress,
                        eastMeters,
                        northMeters,
                        PlanetRadiusMeters);
                    chunks.Add(ToChunkCoordinate(sampleAddress));
                }
            }
        }

        return chunks.ToArray();
    }
}

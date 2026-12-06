using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;

namespace WorldEngine.Streaming;

public sealed record SurfaceStreamingPlan(IReadOnlyList<CubeSphereChunkCoordinate> Desired,
    IReadOnlySet<CubeSphereChunkCoordinate> Retained,CubeSphereChunkCoordinate Current,CubeSphereChunkCoordinate Predicted)
{
    public static SurfaceStreamingPlan Create(CubeSphereChunkAddressing addressing,MetricPosition position,
        Vector3D velocity,int radius,double predictionSeconds)
    {
        if(radius<1||radius>5||!double.IsFinite(predictionSeconds)||predictionSeconds<0||predictionSeconds>60)
            throw new ArgumentOutOfRangeException();
        var planetRadius=addressing.PlanetRadiusMeters;
        var current=PlanetCoordinates.ToSurface(position,planetRadius);
        var displacement=velocity*predictionSeconds;
        // Keep the prediction window connected to the current window.
        var maximum=addressing.ChunkSizeMeters*radius;
        if(displacement.Length()>maximum)displacement=displacement.Normalize()*maximum;
        var predicted=PlanetCoordinates.ToSurface(position.Translate(displacement),planetRadius);
        var currentKey=addressing.ToChunkCoordinate(current);var predictedKey=addressing.ToChunkCoordinate(predicted);
        var desired=addressing.EnumerateWindow(current,radius).Concat(addressing.EnumerateWindow(predicted,radius))
            .Distinct().OrderBy(k=>k==currentKey?0:k==predictedKey?1:2)
            .ThenBy(k=>(CubeSphereProjection.ToPlanetPosition(addressing.GetChunkCenterAddress(k),planetRadius)-position.ToMetres()).LengthSquared()).ToArray();
        var retained=addressing.EnumerateWindow(current,radius+1).Concat(addressing.EnumerateWindow(predicted,radius+1)).ToHashSet();
        return new(desired,retained,currentKey,predictedKey);
    }
}

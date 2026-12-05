using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Features.Mountains;
using MineIT.WorldGeneration.Terrain.Features.Rifts;

namespace MineIT.WorldGeneration.Terrain.Features.Shared;

internal static class TectonicFeatureSpatialQuery
{
    public static bool IsMountainWithinInfluence(
        PlanetDefinition planet,
        Vector3D unitDirection,
        SurfaceFeatureLocalCoordinates local,
        MountainRangeFeature feature)
    {
        var influenceMeters = feature.FoothillWidthMeters * SurfaceFeatureRegionGrid.FeatureInfluenceMargin;
        if (influenceMeters <= 0d)
            return false;

        if (feature.SpineUnitDirections.Count >= 2)
        {
            var proximity = MountainRangeSphericalGeometry.DistanceToPolylineMeters(
                unitDirection,
                feature.SpineUnitDirections,
                planet.RadiusMeters);
            return proximity.DistanceMeters <= influenceMeters;
        }

        if (feature.Face != local.Face || feature.SpinePoints.Count < 2)
            return false;

        var localProximity = TerrainShapeMath.DistanceToPolylineMeters(
            local.LocalXMeters,
            local.LocalZMeters,
            feature.SpinePoints);
        return localProximity.DistanceMeters <= influenceMeters;
    }

    public static bool IsRiftWithinInfluence(
        PlanetDefinition planet,
        Vector3D unitDirection,
        RiftValleyFeature feature)
    {
        if (feature.SpineUnitDirections.Count < 2)
            return false;

        var influenceMeters = feature.TroughWidthMeters * SurfaceFeatureRegionGrid.FeatureInfluenceMargin;
        if (influenceMeters <= 0d)
            return false;

        var proximity = MountainRangeSphericalGeometry.DistanceToPolylineMeters(
            unitDirection,
            feature.SpineUnitDirections,
            planet.RadiusMeters);
        return proximity.DistanceMeters <= influenceMeters;
    }
}

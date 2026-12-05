using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Planet.Definition;

namespace MineIT.WorldGeneration.Maps.Moisture;

public static class MoistureZoneMapSampler
{
    public static MoistureZoneEvaluation Sample(PlanetDefinition planet, Vector3D unitDirection)
    {
        ArgumentNullException.ThrowIfNull(planet);

        var address = CubeSphereProjection.FromUnitSphere(unitDirection.Normalize(), 0d);
        return planet.ResolvedMoistureZoneMap.Sample(address);
    }
}

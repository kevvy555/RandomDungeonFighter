using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.WorldGeneration.Planet.Definition;

public static class PlanetSurfaceFactory
{
    public static PlanetDefinition WithCalibratedBiomeThresholds(PlanetDefinition planet)
    {
        ArgumentNullException.ThrowIfNull(planet);
        if (planet.CalibratedBiomeThresholds is not null)
            return planet;

        var flags = planet.ResolvedFeatureFlags;
        if (!flags.EnableSurfaceBiomeCalibration || !flags.EnableSurfaceLandformBiomes)
            return planet;

        return planet with
        {
            CalibratedBiomeThresholds = SurfaceBiomeThresholdCalibrator.Calibrate(planet),
        };
    }

    public static IPlanetSurfaceSampler CreateSampler(PlanetDefinition planet) =>
        new ProceduralSurfaceProvider(WithCalibratedBiomeThresholds(planet));

    public static IPlanetSurfaceSampler CreateFlatSampler(PlanetDefinition planet) =>
        new FlatSurfaceProvider(planet);
}

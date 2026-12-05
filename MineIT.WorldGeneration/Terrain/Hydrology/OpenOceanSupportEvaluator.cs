using MineIT.WorldGeneration.Planet.Types;

namespace MineIT.WorldGeneration.Terrain.Hydrology;

/// <summary>
/// Planet-level gate for open-ocean classification (Rule 1 / SupportsOpenOcean).
/// </summary>
internal static class OpenOceanSupportEvaluator
{
    private const float MinimumLiquidAmount = 5f;
    private const float DryAridMinimumLiquidAmount = 15f;

    public static bool SupportsOpenOcean(PlanetDefinition planet)
    {
        if (!planet.ResolvedFeatureFlags.EnableOceanOpenWater)
            return false;

        var liquidAmount = planet.ArchetypeAttributes.Hydrology.WaterPresence * 100f;
        if (liquidAmount < MinimumLiquidAmount)
            return false;

        if (IsGiantPlanet(planet))
            return false;

        return planet.PlanetType switch
        {
            PlanetType.VolcanicRockyPlanet or PlanetType.ToxicVolcanicPlanet => false,
            PlanetType.DryAridRockyPlanet when liquidAmount < DryAridMinimumLiquidAmount => false,
            _ => true,
        };
    }

    private static bool IsGiantPlanet(PlanetDefinition planet) =>
        planet.RadiusMeters >= 30_000_000d;
}

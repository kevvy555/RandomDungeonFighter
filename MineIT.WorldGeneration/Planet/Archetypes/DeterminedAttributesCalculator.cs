using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.SolarSystem;

namespace MineIT.WorldGeneration.Planet.Archetypes;

public sealed record PlanetArchetypeGenerationContext(
    PlanetHeaderRecord Header,
    StarSystemRecord System,
    Content.GenerationContentCatalog Generation,
    PlanetDerivedChainTuning DerivedChains);

public static class DeterminedAttributesCalculator
{
    public static DeterminedClimateValues ComputeClimate(PlanetArchetypeGenerationContext context)
    {
        var header = context.Header;
        var luminosity = context.System.PrimaryStar.LuminositySolarUnits;
        var albedo = ResolveAlbedo(header);
        var perihelionAu = header.OrbitDistanceAU * (1d - header.Eccentricity);
        var aphelionAu = header.OrbitDistanceAU * (1d + header.Eccentricity);

        var baseTemperatureC = EquilibriumBareC(luminosity, header.OrbitDistanceAU, albedo);
        var minTemperatureC = EquilibriumBareC(luminosity, aphelionAu, albedo);
        var maxTemperatureC = EquilibriumBareC(luminosity, perihelionAu, albedo);
        var thermalClass = ClassifyThermalClass(
            baseTemperatureC,
            minTemperatureC,
            maxTemperatureC,
            header.Eccentricity);

        return new DeterminedClimateValues(
            baseTemperatureC,
            minTemperatureC,
            maxTemperatureC,
            thermalClass,
            albedo);
    }

    public static double ResolvePlanetAgeGa(PlanetArchetypeGenerationContext context) =>
        Math.Clamp(context.System.StarSystemAgeGa, 0.1, 13.0);

    private static double ResolveAlbedo(PlanetHeaderRecord header)
    {
        var albedo = header.PlanetTypeHint switch
        {
            "Icy" => 0.60,
            "Giant" => 0.45,
            _ => 0.30,
        };

        if ((string.Equals(header.PlanetTypeHint, "Rocky", StringComparison.OrdinalIgnoreCase)
                || string.Equals(header.PlanetTypeHint, "Unknown", StringComparison.OrdinalIgnoreCase))
            && string.Equals(header.OrbitZone, "Frozen", StringComparison.OrdinalIgnoreCase))
        {
            albedo = 0.45;
        }

        return albedo;
    }

    private static double EquilibriumBareC(double luminositySolarUnits, double orbitDistanceAu, double albedo)
    {
        var flux = luminositySolarUnits / Math.Max(orbitDistanceAu * orbitDistanceAu, 1e-6);
        var kelvin = 278d * Math.Pow(flux * (1d - albedo), 0.25);
        return Math.Clamp(kelvin - 273.15, -250d, 600d);
    }

    private static PlanetThermalClass ClassifyThermalClass(
        double baseTemperatureC,
        double minTemperatureC,
        double maxTemperatureC,
        double eccentricity)
    {
        if (eccentricity < 0.15)
        {
            if (baseTemperatureC < -80d)
                return PlanetThermalClass.Cold;

            if (baseTemperatureC > 50d)
                return PlanetThermalClass.Hot;

            return PlanetThermalClass.Temperate;
        }

        if (maxTemperatureC > 50d)
            return PlanetThermalClass.Hot;

        if (minTemperatureC < -80d)
            return PlanetThermalClass.Cold;

        return PlanetThermalClass.Temperate;
    }
}

public readonly record struct DeterminedClimateValues(
    double BaseTemperatureC,
    double MinTemperatureC,
    double MaxTemperatureC,
    PlanetThermalClass ThermalClass,
    double Albedo);

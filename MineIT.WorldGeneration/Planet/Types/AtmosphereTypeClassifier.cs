using MineIT.WorldGeneration.Planet.Archetypes;
using MineIT.WorldGeneration.Planet.Derived;

namespace MineIT.WorldGeneration.Planet.Types;

public static class AtmosphereTypeClassifier
{
    public static AtmosphereType Classify(PlanetArchetypeAttributes attributes)
    {
        ArgumentNullException.ThrowIfNull(attributes);

        var atmosphericDensity = attributes.Atmosphere.AtmosphericDensity * 100f;
        var oxygenLevel = attributes.Atmosphere.OxygenLevel * 100f;
        var toxicityPotential = attributes.Chemistry.ToxicityPotential * 100f;
        var baseTemperatureC = attributes.Climate.BareBaseTemperatureC;
        var thermalClass = attributes.Climate.ThermalClass;

        if (atmosphericDensity < 5f)
            return AtmosphereType.None;

        if (atmosphericDensity < 15f)
            return AtmosphereType.Trace;

        if (thermalClass == PlanetThermalClass.Hot
            && atmosphericDensity >= 60f
            && baseTemperatureC > 120f)
            return AtmosphereType.HotGreenhouse;

        if (thermalClass == PlanetThermalClass.Cold && atmosphericDensity >= 20f)
            return AtmosphereType.Cryogenic;

        if (toxicityPotential >= 55f || (oxygenLevel < 5f && toxicityPotential >= 35f))
            return AtmosphereType.Toxic;

        if (oxygenLevel >= 18f && atmosphericDensity >= 25f && toxicityPotential < 35f)
            return AtmosphereType.Breathable;

        if (atmosphericDensity >= 75f)
            return AtmosphereType.Dense;

        if (atmosphericDensity < 40f)
            return AtmosphereType.Thin;

        return AtmosphereType.Thin;
    }
}

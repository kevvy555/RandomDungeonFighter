using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Planet.Profiles.Tuning;

namespace MineIT.WorldGeneration.Planet.Archetypes;

public static class DerivedArchetypePropertyCalculator

{

    public static void Compute(ArchetypeGenerationState state, PlanetDerivedChainTuning? tuning = null)

    {

        var t = tuning ?? PlanetDerivedChainTuning.Default;

        state.PlanetSize = ComputePlanetSize(state.RadiusKm, t.PlanetSize);

        ComputeChainA(state, t.ChainA);

        ComputeChainB(state, t.ChainB);

        ComputeChainC(state);

        ComputeChainD(state, t);

        ComputeChainE(state, t.ChainE);
        state.GeologyAgeBand = ResolveGeologyAgeBand(state.PlanetAgeGa);
        state.EscapeVelocityKmS = ComputeEscapeVelocityKmS(state.GravityG, state.RadiusKm);
        state.ProvisionalSeaLevel = ComputeProvisionalSeaLevel(state, t.ProvisionalSeaLevel);
    }

    private static GeologyPlanetAgeBand ResolveGeologyAgeBand(double planetAgeGa) =>
        planetAgeGa switch
        {
            < 2d => GeologyPlanetAgeBand.Young,
            < 6d => GeologyPlanetAgeBand.Mature,
            < 10d => GeologyPlanetAgeBand.Ancient,
            _ => GeologyPlanetAgeBand.Dead,
        };

    private static float ComputeEscapeVelocityKmS(float gravityG, double radiusKm) =>
        (float)(Math.Sqrt(19613.3d * gravityG * radiusKm) / 1000d);



    private static float ComputePlanetSize(double radiusKm, PlanetSizeTuning tuning) =>

        (float)Math.Clamp(

            ((radiusKm - tuning.RadiusMinKm) / (tuning.RadiusMaxKm - tuning.RadiusMinKm)) * 100d,

            0d,

            100d);



    private static void ComputeChainA(ArchetypeGenerationState state, PlanetDerivedChainATuning t)

    {

        var heat = (state.InternalHeatPotential * t.HeatInternalWeight) + (state.Volcanism * t.HeatVolcanismWeight);

        var sizeFactor = t.SizeFactorBase + (state.PlanetSize * t.SizeFactorScale);

        var ageDecay = Math.Clamp(1f - ((float)state.PlanetAgeGa / t.AgeDecayDivisor), t.AgeDecayMin, 1f);

        state.TectonicActivity = Math.Clamp(heat * sizeFactor * ageDecay, 0f, 100f);

        RecomputeGeologyFromTectonicActivity(state, t);

    }

    public static void RecomputeGeologyFromTectonicActivity(
        ArchetypeGenerationState state,
        PlanetDerivedChainATuning? chainA = null)
    {
        ArgumentNullException.ThrowIfNull(state);

        var t = chainA ?? PlanetDerivedChainTuning.Default.ChainA;
        var mobility = state.TectonicActivity / 100f;

        state.CrustThickness = Math.Clamp(

            t.CrustThicknessBase - (mobility * t.CrustThicknessMobilityScale) + (state.PlanetSize * t.CrustThicknessSizeScale),

            t.CrustThicknessMin,

            t.CrustThicknessMax);



        state.CrustComplexity = Math.Clamp(

            (state.TectonicActivity * t.CrustComplexityTectonicWeight)

            + (state.Volcanism * t.CrustComplexityVolcanismWeight)

            + (state.RadioactivePotential * t.CrustComplexityRadioactiveWeight)

            + ((t.CrustThicknessMax - state.CrustThickness) * t.CrustComplexityThinCrustWeight),

            0f,

            100f);



        var gravityCompress = Math.Clamp(

            t.GravityCompressBase - (state.PlanetSize * t.GravityCompressScale),

            t.GravityCompressMin,

            1f);

        state.MountainStrength = Math.Clamp(

            ((state.TectonicActivity * t.MountainTectonicWeight)

                + (state.CrustComplexity * t.MountainComplexityWeight)

                + (state.Volcanism * t.MountainVolcanismWeight))

            * gravityCompress,

            0f,

            100f);

    }



    private static void ComputeChainB(ArchetypeGenerationState state, PlanetDerivedChainBTuning t)

    {

        state.ChemicalReactivity = Math.Clamp(

            (state.Volcanism * t.ReactivityVolcanismWeight) + (state.SulphurAbundance * t.ReactivitySulphurWeight),

            0f,

            100f);

        state.ToxicityPotential = Math.Clamp(

            (state.SulphurAbundance * t.ToxicitySulphurWeight)

            + (state.Volcanism * t.ToxicityVolcanismWeight)

            + (state.CarbonAbundance * t.ToxicityCarbonWeight),

            0f,

            100f);

    }



    private static void ComputeChainC(ArchetypeGenerationState state)

    {

        var hydrology = HydrologyDerivedPropertiesCalculator.Compute(

            new HydrologyDerivedInputs(

                state.ThermalClass,

                state.BaseTemperatureC,

                state.LiquidAmount,

                state.AtmosphericDensity));



        state.EvaporationStrength = hydrology.EvaporationStrength;

        state.MoistureLevel = hydrology.MoistureLevel;

        state.RainfallStrength = hydrology.RainfallStrength;

        state.BasinFillScale = hydrology.BasinFillScale;



        state.IcePotential = state.ThermalClass == PlanetThermalClass.Cold

            ? Math.Clamp(state.LiquidAmount / 100f, 0f, 1f)

            : Math.Clamp(state.LiquidAmount * 0.05f / 100f, 0f, 0.25f);



        state.LiquidStability = state.ThermalClass switch

        {

            PlanetThermalClass.Cold => Math.Clamp(0.20f + (state.LiquidAmount * 0.002f), 0f, 0.45f),

            PlanetThermalClass.Hot => Math.Clamp(0.10f + (state.LiquidAmount * 0.004f), 0f, 0.35f),

            _ => Math.Clamp(0.40f + (state.LiquidAmount * 0.006f), 0f, 1f),

        };

    }



    private static void ComputeChainD(ArchetypeGenerationState state, PlanetDerivedChainTuning tuning)

    {

        var t = tuning.ChainD;

        var thinAtmo = 1f - (state.AtmosphericDensity / 100f);

        state.TemperatureVariation = Math.Clamp(

            (thinAtmo * t.TemperatureVariationThinAtmoScale)

            + (state.Volcanism * t.TemperatureVariationVolcanismWeight)

            + (Math.Abs(state.BaseTemperatureC) * t.TemperatureVariationAbsTempScale),

            0f,

            100f);



        state.ElevationCoolingStrength = Math.Clamp(state.AtmosphericDensity * t.ElevationCoolingAtmoScale, 0f, 100f);

        var branchTuning = PlanetTemperatureTuning.ForThermalClass(state.ThermalClass);
        var effectiveMaxPoleCoolingC =
            PlanetTemperatureTuning.MaxPoleCoolingC
            * branchTuning.MaxPoleCoolingScale;
        state.LatitudeTemperatureStrength = Math.Clamp(
            (float)(branchTuning.TargetPoleOffsetBelowEquatorC / effectiveMaxPoleCoolingC * 100d),
            0f,
            100f);

        state.RegionalTemperatureNoise = Math.Clamp(

            (state.Volcanism * t.RegionalTempVolcanismWeight)

            + (state.CrustComplexity * t.RegionalTempComplexityWeight)

            + (state.LiquidAmount * t.RegionalTempLiquidWeight)

            + (state.AtmosphericDensity * t.RegionalTempAtmoWeight),

            0f,

            100f);



        state.AtmosphereGreenhouseDeltaC = Math.Clamp(

            (state.AtmosphericDensity * t.GreenhouseAtmoWeight) + (state.CarbonAbundance * t.GreenhouseCarbonWeight),

            0f,

            t.GreenhouseMaxC);



        state.LifeFeasibility = ComputeLifeFeasibility(state, tuning.LifeFeasibility);

        state.PhotosyntheticCoverage = Math.Clamp(state.BiosphereVigor * state.LifeFeasibility, 0f, 100f);

        state.OxygenLevel = ComputeOxygenLevel(state, t);

    }



    private static void ComputeChainE(ArchetypeGenerationState state, PlanetDerivedChainETuning t)

    {

        state.GravityG = Math.Clamp(

            (float)(t.GravityEarthG * state.DensityGcm3 * Math.Pow(state.RadiusKm / t.GravityEarthRadiusKm, 3)),

            t.GravityMin,

            t.GravityMax);

    }



    private static float ComputeLifeFeasibility(ArchetypeGenerationState state, PlanetLifeFeasibilityTuning t)

    {

        if (state.ThermalClass == PlanetThermalClass.Cold || state.ThermalClass == PlanetThermalClass.Hot)

            return 0f;



        var temperatureTerm = Math.Clamp(

            (state.BaseTemperatureC + t.TemperatureTermOffset) / t.TemperatureTermDivisor,

            0f,

            1f);

        var liquidTerm = Math.Clamp(state.LiquidAmount / 100f, 0f, 1f);

        var atmoTerm = Math.Clamp(state.AtmosphericDensity / 100f, 0f, 1f);

        return Math.Clamp(

            (temperatureTerm * t.TemperatureTermWeight) + (liquidTerm * t.LiquidTermWeight) + (atmoTerm * t.AtmoTermWeight),

            0f,

            1f);

    }



    private static float ComputeOxygenLevel(ArchetypeGenerationState state, PlanetDerivedChainDTuning t)

    {

        if (state.ThermalClass == PlanetThermalClass.Temperate)

        {

            return Math.Clamp(

                (state.PhotosyntheticCoverage * t.OxygenTemperatePhotoWeight)

                + (state.AtmosphericDensity * t.OxygenTemperateAtmoWeight),

                0f,

                100f);

        }



        var phaseWeight = state.ThermalClass == PlanetThermalClass.Cold ? t.OxygenColdPhaseWeight : t.OxygenColdHotPhaseWeight;

        var liquidAndIceFraction = Math.Clamp((state.LiquidAmount * phaseWeight) / 100f, 0f, 1f);

        return Math.Clamp(t.OxygenBaseScale * liquidAndIceFraction, 0f, 100f);

    }



    private static float ComputeProvisionalSeaLevel(ArchetypeGenerationState state, PlanetProvisionalSeaLevelTuning t)

    {

        var liquidNorm = Math.Clamp(state.LiquidAmount / 100f, 0f, 1f);

        var reliefFactor = Math.Clamp(

            1f - (state.ContinentalHeightVariation / t.ReliefVariationDivisor),

            t.ReliefFactorMin,

            1f);

        return Math.Clamp((t.LiquidBase + (liquidNorm * t.LiquidScale)) * reliefFactor, t.MinLevel, t.MaxLevel);

    }

}



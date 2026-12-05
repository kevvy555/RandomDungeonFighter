using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Generation.Tables;
using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Seeds;
using MineIT.WorldGeneration.SolarSystem;

namespace MineIT.WorldGeneration.Planet.Archetypes;

public static class PlanetArchetypeRollExecutor
{
    private const float DryHotLiquidThreshold = 10f;
    private const double HydrocarbonCarbonBiasThreshold = 0.15;

    public static void ExecuteConstrainedRolls(
        ArchetypeGenerationState state,
        PlanetHeaderRecord header,
        PlanetRollTables tables,
        int planetSeed)
    {
        RollLiquidAmount(state, header, tables, planetSeed);
        RollBiosphereVigor(state, tables, planetSeed);
        RollVolcanism(state, header, tables, planetSeed);
        RollSulphurAbundance(state, header, tables, planetSeed);
        RollCarbonAbundance(state, header, tables, planetSeed);
    }

    public static void ExecuteRandomRolls(
        ArchetypeGenerationState state,
        PlanetRollTables tables,
        int planetSeed)
    {
        var randomSeed = SeedDerivation.DeriveSubSeed(planetSeed, "random-flavor");
        foreach (var entry in tables.RandomRolls)
        {
            var value = (float)DeterministicRng.Uniform(entry.Range.Min, entry.Range.Max, randomSeed);
            randomSeed = SeedDerivation.DeriveSubSeed(randomSeed, entry.Property);
            ApplyRandomProperty(state, entry.Property, value);
        }
    }

    private static void RollLiquidAmount(
        ArchetypeGenerationState state,
        PlanetHeaderRecord header,
        PlanetRollTables tables,
        int planetSeed)
    {
        var branch = FindBranch(tables, "Hydrology.LiquidAmount", BuildThermalCondition(state.ThermalClass));
        state.LiquidAmount = RollSkewedBranch(
            branch,
            header.PlanetVolatileBias,
            SeedDerivation.DeriveSubSeed(planetSeed, "node-LiquidAmount"));
    }

    private static void RollBiosphereVigor(
        ArchetypeGenerationState state,
        PlanetRollTables tables,
        int planetSeed)
    {
        if (state.ThermalClass != PlanetThermalClass.Temperate)
        {
            state.BiosphereVigor = 0f;
            return;
        }

        var branch = FindBranch(tables, "Biology.BiosphereVigor", "ThermalClass=Temperate");
        state.BiosphereVigor = RollSkewedBranch(
            branch,
            skew: 0,
            SeedDerivation.DeriveSubSeed(planetSeed, "node-BiosphereVigor"));
    }

    private static void RollVolcanism(
        ArchetypeGenerationState state,
        PlanetHeaderRecord header,
        PlanetRollTables tables,
        int planetSeed)
    {
        var condition = state.ThermalClass switch
        {
            PlanetThermalClass.Hot when state.LiquidAmount < DryHotLiquidThreshold =>
                "ThermalClass=Hot,LiquidAmount<DryHot",
            PlanetThermalClass.Hot =>
                "ThermalClass=Hot,LiquidAmount>=DryHot",
            _ => BuildThermalCondition(state.ThermalClass),
        };

        var branch = FindBranch(tables, "Geology.Volcanism", condition);
        state.Volcanism = RollSkewedBranch(
            branch,
            ResolveOrbitZoneVolcanismModifier(header.OrbitZone),
            SeedDerivation.DeriveSubSeed(planetSeed, "node-Volcanism"));
    }

    private static void RollSulphurAbundance(
        ArchetypeGenerationState state,
        PlanetHeaderRecord header,
        PlanetRollTables tables,
        int planetSeed)
    {
        var seed = SeedDerivation.DeriveSubSeed(planetSeed, "node-SulphurAbundance");
        if (state.ThermalClass == PlanetThermalClass.Cold)
        {
            var mediumWeight = Math.Clamp(0.40 + (header.PlanetSulphurBias * 0.50), 0.10, 0.90);
            var pick = DeterministicRng.HashToUnitInterval(seed);
            if (pick < mediumWeight)
            {
                state.SulphurAbundance = (float)DeterministicRng.Uniform(
                    30,
                    60,
                    SeedDerivation.DeriveSubSeed(seed, "medium"));
            }
            else
            {
                state.SulphurAbundance = (float)DeterministicRng.Uniform(
                    0,
                    30,
                    SeedDerivation.DeriveSubSeed(seed, "low"));
            }

            return;
        }

        var branch = FindBranch(
            tables,
            "Chemistry.SulphurAbundance",
            BuildThermalCondition(state.ThermalClass));
        state.SulphurAbundance = RollSkewedBranch(branch, header.PlanetSulphurBias, seed);
    }

    private static void RollCarbonAbundance(
        ArchetypeGenerationState state,
        PlanetHeaderRecord header,
        PlanetRollTables tables,
        int planetSeed)
    {
        var condition = state.ThermalClass == PlanetThermalClass.Cold
            && header.PlanetCarbonBias > HydrocarbonCarbonBiasThreshold
            ? "ThermalClass=Cold,HydrocarbonBand"
            : BuildThermalCondition(state.ThermalClass);

        var branch = FindBranch(tables, "Chemistry.CarbonAbundance", condition);
        state.CarbonAbundance = RollSkewedBranch(
            branch,
            header.PlanetCarbonBias,
            SeedDerivation.DeriveSubSeed(planetSeed, "node-CarbonAbundance"));
    }

    private static PlanetConstrainedBranchEntry FindBranch(
        PlanetRollTables tables,
        string property,
        string condition)
    {
        var match = tables.ConstrainedBranches.FirstOrDefault(entry =>
            string.Equals(entry.Property, property, StringComparison.OrdinalIgnoreCase)
            && string.Equals(entry.Condition, condition, StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            throw new InvalidOperationException(
                $"Missing constrained branch for {property} with condition '{condition}'.");
        }

        return match;
    }

    private static float RollSkewedBranch(
        PlanetConstrainedBranchEntry branch,
        double skew,
        int seed)
    {
        var rollUnit = DeterministicRng.HashToUnitInterval(seed);
        var skewT = Math.Clamp(rollUnit + (skew * branch.SkewScale), 0d, 1d);
        return (float)Math.Clamp(
            branch.Range.Min + ((branch.Range.Max - branch.Range.Min) * skewT),
            branch.Range.Min,
            branch.Range.Max);
    }

    private static void ApplyRandomProperty(ArchetypeGenerationState state, string property, float value)
    {
        switch (property)
        {
            case "Elevation.BaseHeightBias":
                state.BaseHeightBias = value;
                break;
            case "Elevation.ContinentalHeightVariation":
                state.ContinentalHeightVariation = value;
                break;
            case "Elevation.TerrainRoughness":
                state.TerrainRoughness = value;
                break;
            case "Elevation.BasinStrength":
                state.BasinStrength = value;
                break;
            case "Elevation.LandmassCoherence":
                state.LandmassCoherence = value;
                break;
            case "Geology.DensityGcm3":
                state.DensityGcm3 = value;
                break;
            case "Geology.InternalHeatPotential":
                state.InternalHeatPotential = value;
                break;
            case "Geology.MetalRichness":
                state.MetalRichness = value;
                break;
            case "Atmosphere.AtmosphericDensity":
                state.AtmosphericDensity = value;
                break;
            default:
                throw new InvalidOperationException($"Unknown random roll property '{property}'.");
        }
    }

    private static string BuildThermalCondition(PlanetThermalClass thermalClass) =>
        $"ThermalClass={thermalClass}";

    private static double ResolveOrbitZoneVolcanismModifier(string orbitZone) =>
        orbitZone switch
        {
            "Inner" => 0.12,
            "Habitable" => 0.0,
            "Outer" => -0.04,
            "Frozen" => -0.06,
            _ => 0.0,
        };
}

namespace MineIT.WorldGeneration.Planet.Types;

internal sealed record PlanetTypeShowcaseTuningEntry(
    float LiquidAmountDelta = 0f,
    float VolcanismDelta = 0f,
    float BiosphereVigorDelta = 0f,
    float SulphurAbundanceDelta = 0f,
    float CarbonAbundanceDelta = 0f,
    float MetalRichnessDelta = 0f,
    float AtmosphericDensityDelta = 0f,
    float InternalHeatPotentialDelta = 0f,
    float BaseHeightBiasDelta = 0f,
    float BasinStrengthDelta = 0f,
    float ContinentalHeightVariationDelta = 0f,
    float TerrainRoughnessDelta = 0f,
    float LandmassCoherenceDelta = 0f,
    float TectonicActivityDelta = 0f,
    float? DensityGcm3 = null);

/// <summary>
/// Per-type override deltas applied on top of centroid-derived showcase presets.
/// </summary>
internal static class PlanetTypeShowcaseTuning
{
    private static readonly IReadOnlyDictionary<PlanetType, PlanetTypeShowcaseTuningEntry> Entries =
        new Dictionary<PlanetType, PlanetTypeShowcaseTuningEntry>
        {
            [PlanetType.StandardRockyPlanet] = new(LandmassCoherenceDelta: 10f),
            [PlanetType.ToxicVolcanicPlanet] = new(VolcanismDelta: 5f, SulphurAbundanceDelta: 5f),
            [PlanetType.MetallicRockyPlanet] = new(MetalRichnessDelta: 8f, AtmosphericDensityDelta: -10f),
            [PlanetType.CarbonRichPlanet] = new(CarbonAbundanceDelta: 8f),
            [PlanetType.CryogenicHydrocarbonWorld] = new(LiquidAmountDelta: 8f),
            [PlanetType.DryAridRockyPlanet] = new(LiquidAmountDelta: -8f, BasinStrengthDelta: -20f),
            [PlanetType.AlkalineEvaporitePlanet] = new(LiquidAmountDelta: -5f, BasinStrengthDelta: -15f),
            [PlanetType.WaterAlteredRockyPlanet] = new(LiquidAmountDelta: 5f, BasinStrengthDelta: 10f),
            [PlanetType.FormerOceanPlanet] = new(LiquidAmountDelta: -10f, CarbonAbundanceDelta: 5f),
            [PlanetType.HabitableTemperateWorld] = new(
                BiosphereVigorDelta: 5f,
                BasinStrengthDelta: 5f,
                LandmassCoherenceDelta: 5f,
                InternalHeatPotentialDelta: 75f),
            [PlanetType.BiologicalPlanet] = new(
                LiquidAmountDelta: 5f,
                BiosphereVigorDelta: 10f,
                AtmosphericDensityDelta: 8f),
            [PlanetType.ChemicallyActivePlanet] = new(
                SulphurAbundanceDelta: 5f,
                VolcanismDelta: 5f),
            [PlanetType.OxidisingPlanet] = new(LiquidAmountDelta: -8f, AtmosphericDensityDelta: -12f),
            [PlanetType.GeologicallyComplexPlanet] = new(
                VolcanismDelta: 5f,
                TerrainRoughnessDelta: 10f,
                ContinentalHeightVariationDelta: 8f),
            [PlanetType.AncientRadioactiveRockyPlanet] = new(LiquidAmountDelta: -8f, InternalHeatPotentialDelta: -10f),
            [PlanetType.StableMineralRichWorld] = new(MetalRichnessDelta: 5f, VolcanismDelta: -8f),
            [PlanetType.HighPressureGeologicalWorld] = new(
                DensityGcm3: 8.5f,
                AtmosphericDensityDelta: -8f),
            [PlanetType.CryogenicWorld] = new(LiquidAmountDelta: 5f),
            [PlanetType.GasRichPlanet] = new(AtmosphericDensityDelta: 10f, LiquidAmountDelta: -8f),
            [PlanetType.WaterWorld] = new(
                LiquidAmountDelta: 8f,
                BasinStrengthDelta: 10f,
                LandmassCoherenceDelta: -15f),
            [PlanetType.ExtremeReliefWorld] = new(
                LiquidAmountDelta: -15f,
                TerrainRoughnessDelta: 15f,
                LandmassCoherenceDelta: 10f),
            [PlanetType.SuperRidgeWorld] = new(
                LiquidAmountDelta: -22f,
                VolcanismDelta: 5f,
                TerrainRoughnessDelta: 15f,
                ContinentalHeightVariationDelta: 10f,
                LandmassCoherenceDelta: 10f,
                TectonicActivityDelta: 5f),
        };

    internal static PlanetTypeShowcaseTuningEntry For(PlanetType planetType) =>
        Entries.TryGetValue(planetType, out var entry) ? entry : new PlanetTypeShowcaseTuningEntry();
}

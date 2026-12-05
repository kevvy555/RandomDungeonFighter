namespace MineIT.WorldGeneration.Planet.Archetypes;

/// <summary>
/// Optional pre-derived archetype values (0–100 scale on <see cref="ArchetypeGenerationState"/>).
/// Applied after constrained/random rolls and before the derived property chain.
/// </summary>
public sealed record ArchetypePreDerivedOverrides
{
    public float? LiquidAmount { get; init; }

    public float? Volcanism { get; init; }

    public float? BiosphereVigor { get; init; }

    public float? SulphurAbundance { get; init; }

    public float? CarbonAbundance { get; init; }

    public float? BaseHeightBias { get; init; }

    public float? ContinentalHeightVariation { get; init; }

    public float? TerrainRoughness { get; init; }

    public float? BasinStrength { get; init; }

    public float? LandmassCoherence { get; init; }

    public float? InternalHeatPotential { get; init; }

    public float? MetalRichness { get; init; }

    public float? AtmosphericDensity { get; init; }

    public float? DensityGcm3 { get; init; }

    public ArchetypePreDerivedOverrides Merge(ArchetypePreDerivedOverrides? other)
    {
        if (other is null)
            return this;

        return new ArchetypePreDerivedOverrides
        {
            LiquidAmount = other.LiquidAmount ?? LiquidAmount,
            Volcanism = other.Volcanism ?? Volcanism,
            BiosphereVigor = other.BiosphereVigor ?? BiosphereVigor,
            SulphurAbundance = other.SulphurAbundance ?? SulphurAbundance,
            CarbonAbundance = other.CarbonAbundance ?? CarbonAbundance,
            BaseHeightBias = other.BaseHeightBias ?? BaseHeightBias,
            ContinentalHeightVariation = other.ContinentalHeightVariation ?? ContinentalHeightVariation,
            TerrainRoughness = other.TerrainRoughness ?? TerrainRoughness,
            BasinStrength = other.BasinStrength ?? BasinStrength,
            LandmassCoherence = other.LandmassCoherence ?? LandmassCoherence,
            InternalHeatPotential = other.InternalHeatPotential ?? InternalHeatPotential,
            MetalRichness = other.MetalRichness ?? MetalRichness,
            AtmosphericDensity = other.AtmosphericDensity ?? AtmosphericDensity,
            DensityGcm3 = other.DensityGcm3 ?? DensityGcm3,
        };
    }

    public void ApplyTo(ArchetypeGenerationState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (LiquidAmount is float liquidAmount)
            state.LiquidAmount = liquidAmount;

        if (Volcanism is float volcanism)
            state.Volcanism = volcanism;

        if (BiosphereVigor is float biosphereVigor)
            state.BiosphereVigor = biosphereVigor;

        if (SulphurAbundance is float sulphurAbundance)
            state.SulphurAbundance = sulphurAbundance;

        if (CarbonAbundance is float carbonAbundance)
            state.CarbonAbundance = carbonAbundance;

        if (BaseHeightBias is float baseHeightBias)
            state.BaseHeightBias = baseHeightBias;

        if (ContinentalHeightVariation is float continentalHeightVariation)
            state.ContinentalHeightVariation = continentalHeightVariation;

        if (TerrainRoughness is float terrainRoughness)
            state.TerrainRoughness = terrainRoughness;

        if (BasinStrength is float basinStrength)
            state.BasinStrength = basinStrength;

        if (LandmassCoherence is float landmassCoherence)
            state.LandmassCoherence = landmassCoherence;

        if (InternalHeatPotential is float internalHeatPotential)
            state.InternalHeatPotential = internalHeatPotential;

        if (MetalRichness is float metalRichness)
            state.MetalRichness = metalRichness;

        if (AtmosphericDensity is float atmosphericDensity)
            state.AtmosphericDensity = atmosphericDensity;

        if (DensityGcm3 is float densityGcm3)
            state.DensityGcm3 = densityGcm3;
    }
}

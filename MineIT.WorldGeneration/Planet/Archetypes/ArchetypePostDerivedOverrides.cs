namespace MineIT.WorldGeneration.Planet.Archetypes;

/// <summary>
/// Optional derived archetype values (0–100 scale on <see cref="ArchetypeGenerationState"/>).
/// Applied after <see cref="DerivedArchetypePropertyCalculator"/> chain D.
/// </summary>
public sealed record ArchetypePostDerivedOverrides
{
    public float? LatitudeTemperatureStrength { get; init; }

    public float? TectonicActivity { get; init; }

    public ArchetypePostDerivedOverrides Merge(ArchetypePostDerivedOverrides? other)
    {
        if (other is null)
            return this;

        return new ArchetypePostDerivedOverrides
        {
            LatitudeTemperatureStrength = other.LatitudeTemperatureStrength ?? LatitudeTemperatureStrength,
            TectonicActivity = other.TectonicActivity ?? TectonicActivity,
        };
    }

    public void ApplyTo(ArchetypeGenerationState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (LatitudeTemperatureStrength is float latitudeTemperatureStrength)
            state.LatitudeTemperatureStrength = latitudeTemperatureStrength;

        if (TectonicActivity is float tectonicActivity)
            state.TectonicActivity = tectonicActivity;
    }
}

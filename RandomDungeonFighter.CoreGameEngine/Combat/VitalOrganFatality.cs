using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Shared rules for resolving species <see cref="OrganDefinition"/> metadata into
/// non-viability and timer behaviour. Used by <see cref="CriticalInjuryService"/>,
/// <see cref="SeveranceService"/> reporting, and tests.
/// </summary>
public static class VitalOrganFatality
{
    /// <summary>
    /// Returns the first organ definition matching <paramref name="organPartType"/>.
    /// Multiple entries with the same type share one rule row in current data.
    /// </summary>
    public static OrganDefinition? TryGetDefinition(SpeciesDefinition? species, BodyPartType organPartType)
    {
        if (species?.Organs is null)
            return null;

        foreach (var o in species.Organs)
        {
            if (o.OrganType == organPartType)
                return o;
        }

        return null;
    }

    /// <summary>
    /// When <see cref="OrganDefinition.FailureOrganHealthMax"/> is greater than zero,
    /// organ health at or below that value is treated as non-viable (fatal threshold).
    /// When it is zero, only <c>OrganHealth &lt;= 0</c> counts as destroyed / non-viable.
    /// </summary>
    public static bool IsOrganNonViable(float? organHealth, OrganDefinition def)
    {
        if (organHealth is null)
            return false;

        var h = organHealth.Value;
        if (def.FailureOrganHealthMax > 0f)
            return h <= def.FailureOrganHealthMax;

        return h <= 0f;
    }
}

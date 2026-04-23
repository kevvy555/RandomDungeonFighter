using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Validates structural coherence of a <see cref="SpeciesDefinition"/> on load.
/// Fail-fast with descriptive errors so data-entry mistakes are caught early.
/// </summary>
public static class SpeciesDataValidator
{
    /// <summary>
    /// Validates the given species definition. Throws <see cref="InvalidOperationException"/>
    /// with a descriptive message on the first coherence failure found.
    /// </summary>
    public static void Validate(SpeciesDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (string.IsNullOrWhiteSpace(definition.SpeciesId))
            Fail(definition, "SpeciesId is null or empty.");

        if (definition.BodyPartSlots == null || definition.BodyPartSlots.Count == 0)
            Fail(definition, "BodyPartSlots is null or empty.");

        var knownPartTypes = CollectPartTypes(definition.BodyPartSlots);

        ValidateOrgans(definition, knownPartTypes);
        ValidateWearCapabilities(definition, knownPartTypes);
        ValidateSeveranceBleedRates(definition, knownPartTypes);
        ValidateAimedStrikePenalties(definition, knownPartTypes);
    }

    private static HashSet<BodyPartType> CollectPartTypes(IReadOnlyList<BodyPartSlotTemplate> slots)
    {
        var types = new HashSet<BodyPartType>();
        foreach (var slot in slots)
        {
            types.Add(slot.PartType);
            if (slot.SubParts != null)
            {
                foreach (var sub in slot.SubParts)
                    types.Add(sub.PartType);
            }
        }
        return types;
    }

    private static void ValidateOrgans(SpeciesDefinition def, HashSet<BodyPartType> knownPartTypes)
    {
        if (def.Organs == null)
            return;

        foreach (var organ in def.Organs)
        {
            if (organ.Count <= 0)
                Fail(def, $"Organ '{organ.OrganType}' has invalid Count ({organ.Count}). Must be > 0.");

            if (!knownPartTypes.Contains(organ.ContainedIn))
                Fail(def, $"Organ '{organ.OrganType}' references ContainedIn '{organ.ContainedIn}' which does not exist in BodyPartSlots.");

            if (organ.IsVital && organ.DeathTimerSeconds.HasValue && organ.DeathTimerSeconds.Value < 0)
                Fail(def, $"Organ '{organ.OrganType}' has negative DeathTimerSeconds ({organ.DeathTimerSeconds.Value}).");

            if (organ.FailureOrganHealthMax < 0f || organ.FailureOrganHealthMax > 1f)
                Fail(def, $"Organ '{organ.OrganType}' has FailureOrganHealthMax ({organ.FailureOrganHealthMax}) outside [0, 1].");
        }
    }

    private static void ValidateWearCapabilities(SpeciesDefinition def, HashSet<BodyPartType> knownPartTypes)
    {
        if (def.WearCapabilities == null)
            return;

        foreach (var (partType, cap) in def.WearCapabilities)
        {
            if (!knownPartTypes.Contains(partType))
                Fail(def, $"WearCapability references BodyPartType '{partType}' which does not exist in BodyPartSlots.");

            if (cap.MaxWearSlots < 0)
                Fail(def, $"WearCapability for '{partType}' has negative MaxWearSlots ({cap.MaxWearSlots}).");

            if (cap.MaxRings < 0)
                Fail(def, $"WearCapability for '{partType}' has negative MaxRings ({cap.MaxRings}).");
        }
    }

    private static void ValidateSeveranceBleedRates(SpeciesDefinition def, HashSet<BodyPartType> knownPartTypes)
    {
        if (def.SeveranceBleedRates == null)
            return;

        foreach (var (partType, rate) in def.SeveranceBleedRates)
        {
            if (!knownPartTypes.Contains(partType))
                Fail(def, $"SeveranceBleedRates references BodyPartType '{partType}' which does not exist in BodyPartSlots.");

            if (rate < 0f)
                Fail(def, $"SeveranceBleedRates for '{partType}' has negative rate ({rate}).");
        }
    }

    private static void ValidateAimedStrikePenalties(SpeciesDefinition def, HashSet<BodyPartType> knownPartTypes)
    {
        if (def.AimedStrikePenalties == null)
            return;

        foreach (var (partType, _) in def.AimedStrikePenalties)
        {
            if (!knownPartTypes.Contains(partType))
                Fail(def, $"AimedStrikePenalties references BodyPartType '{partType}' which does not exist in BodyPartSlots.");
        }
    }

    private static void Fail(SpeciesDefinition def, string message) =>
        throw new InvalidOperationException($"Species '{def.SpeciesId ?? "(null)"}' validation failed: {message}");
}

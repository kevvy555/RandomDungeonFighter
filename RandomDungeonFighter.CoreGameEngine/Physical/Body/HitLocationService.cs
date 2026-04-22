using System;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Body;

/// <summary>
/// Specifies a target zone for an attack, influencing which body parts are eligible to be hit.
/// </summary>
public enum HitZone
{
    /// <summary>Any body part (weighted by volume).</summary>
    Random,
    /// <summary>Head-area parts (head, ears, eyes, nose).</summary>
    Upper,
    /// <summary>Torso, arms, hands, fingers.</summary>
    Middle,
    /// <summary>Legs, feet, toes.</summary>
    Lower
}

/// <summary>
/// Selects which body part is hit during an attack.
/// Parts are weighted by their volume — larger parts are more likely to be struck.
/// A <see cref="HitZone"/> filter narrows eligible parts.
/// </summary>
public sealed class HitLocationService
{
    /// <summary>
    /// Selects a body part to receive damage, weighted by part volume.
    /// </summary>
    /// <param name="target">The creature being attacked.</param>
    /// <param name="zone">Which body region the attacker is targeting.</param>
    /// <param name="rng">Random number generator for weighted selection.</param>
    /// <returns>The selected body part, or null if the creature has no eligible parts.</returns>
    public BodyPartComponent? SelectHitTarget(CreatureEntity target, HitZone zone, Random rng)
    {
        if (target.BodyParts.Count == 0)
            return null;

        // Build weighted list of eligible parts
        var totalWeight = 0.0;
        Span<double> weights = target.BodyParts.Count <= 64
            ? stackalloc double[target.BodyParts.Count]
            : new double[target.BodyParts.Count];

        for (var i = 0; i < target.BodyParts.Count; i++)
        {
            var part = target.BodyParts[i];
            if (part.IsSevered || part.IsOrgan || !IsInZone(part.PartType, zone))
            {
                weights[i] = 0.0;
                continue;
            }

            var volume = part.Volume;
            weights[i] = volume > 0.0 ? volume : 0.001; // minimum weight for zero-volume parts
            totalWeight += weights[i];
        }

        // If no parts matched the zone, fall back to any non-organ, non-severed part
        if (totalWeight <= 0.0)
        {
            var eligible = target.BodyParts
                .Where(p => !p.IsSevered && !p.IsOrgan)
                .ToList();
            return eligible.Count > 0
                ? eligible[rng.Next(eligible.Count)]
                : null;
        }

        // Weighted random selection
        var roll = rng.NextDouble() * totalWeight;
        var cumulative = 0.0;
        for (var i = 0; i < target.BodyParts.Count; i++)
        {
            cumulative += weights[i];
            if (roll <= cumulative)
                return target.BodyParts[i];
        }

        // Fallback (floating point edge case)
        return target.BodyParts[target.BodyParts.Count - 1];
    }

    private static bool IsInZone(BodyPartType partType, HitZone zone)
    {
        return zone switch
        {
            HitZone.Random => true,
            HitZone.Upper  => partType is BodyPartType.Head or BodyPartType.Ear
                                         or BodyPartType.Eye or BodyPartType.Nose
                                         or BodyPartType.Antenna,
            HitZone.Middle => partType is BodyPartType.Torso or BodyPartType.UpperArm
                                         or BodyPartType.LowerArm or BodyPartType.Hand
                                         or BodyPartType.Finger or BodyPartType.Wing,
            HitZone.Lower  => partType is BodyPartType.UpperLeg or BodyPartType.LowerLeg
                                         or BodyPartType.Foot or BodyPartType.Toe
                                         or BodyPartType.Tail,
            _ => true
        };
    }
}

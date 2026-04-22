using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

/// <summary>
/// Determines whether a wound of a given penetration depth reaches an organ
/// inside the hit body part. Uses <see cref="BodyPartComponent.ChildOrganIds"/>,
/// organ size factor, and weapon penetration bonus.
/// Pure calculation — no side effects.
/// </summary>
public sealed class WoundDepthService
{
    /// <summary>
    /// Rolls whether an organ inside the external body part is hit.
    /// Organ damage is only possible for body parts that contain organs (torso, head).
    /// Limbs, hands, feet, and other extremities never risk organ damage.
    /// </summary>
    /// <param name="externalPart">The external body part that was struck.</param>
    /// <param name="depth">Tissue penetration depth from <see cref="TissueDepthService"/>.</param>
    /// <param name="weaponType">Weapon type for penetration modifier.</param>
    /// <param name="allBodyParts">All body parts on the creature (for organ lookup).</param>
    /// <param name="rng">Random number generator for organ targeting roll.</param>
    /// <returns>The organ body part hit, or null if no organ was reached.</returns>
    public BodyPartComponent? RollOrganHit(
        BodyPartComponent externalPart,
        PenetrationDepth depth,
        WeaponType weaponType,
        IReadOnlyList<BodyPartComponent> allBodyParts,
        Random rng)
    {
        // Only torso and head contain organs — gate all other body parts
        if (externalPart.PartType != BodyPartType.Torso && externalPart.PartType != BodyPartType.Head)
            return null;

        // Only OrganReach depth can hit organs via penetration
        if (depth < PenetrationDepth.OrganReach)
            return null;

        if (externalPart.ChildOrganIds.Count == 0)
            return null;

        // Build list of candidate organs
        var candidates = new List<BodyPartComponent>();
        foreach (var organId in externalPart.ChildOrganIds)
        {
            for (int i = 0; i < allBodyParts.Count; i++)
            {
                if (allBodyParts[i].ComponentId.Value == organId && !allBodyParts[i].IsSevered)
                {
                    candidates.Add(allBodyParts[i]);
                    break;
                }
            }
        }

        if (candidates.Count == 0)
            return null;

        // Weapon penetration bonus increases chance to hit an organ
        var config = WeaponPenetrationConfig.Defaults.TryGetValue(weaponType, out var wpc)
            ? wpc
            : null;

        float baseChance = 0.5f;
        if (config != null)
            baseChance += config.PenetrationModifier * 0.3f;

        baseChance = Math.Clamp(baseChance, 0.1f, 0.95f);

        if (rng.NextDouble() > baseChance)
            return null;

        // Select a random organ from candidates (weighted equally)
        return candidates[rng.Next(candidates.Count)];
    }

    /// <summary>
    /// Blunt trauma organ damage path: force transmission can damage internal organs
    /// without penetrating tissue layers. Only fires for DeepWound+ on torso/head.
    /// Bypasses the tissue depth system entirely.
    /// </summary>
    public BodyPartComponent? RollBluntTraumaOrganHit(
        BodyPartComponent externalPart,
        WoundSeverity severity,
        IReadOnlyList<BodyPartComponent> allBodyParts,
        Random rng)
    {
        // Only torso and head can suffer blunt organ trauma
        if (externalPart.PartType != BodyPartType.Torso && externalPart.PartType != BodyPartType.Head)
            return null;

        // Requires at least DeepWound (Internal Bruising) for force transmission
        if (severity < WoundSeverity.DeepWound)
            return null;

        if (externalPart.ChildOrganIds.Count == 0)
            return null;

        var candidates = new List<BodyPartComponent>();
        foreach (var organId in externalPart.ChildOrganIds)
        {
            for (int i = 0; i < allBodyParts.Count; i++)
            {
                if (allBodyParts[i].ComponentId.Value == organId && !allBodyParts[i].IsSevered)
                {
                    candidates.Add(allBodyParts[i]);
                    break;
                }
            }
        }

        if (candidates.Count == 0)
            return null;

        // Blunt trauma organ hit chance: lower than piercing (force transmission is less precise)
        // DeepWound: 30% base, Severed: 60% base
        float baseChance = severity >= WoundSeverity.Severed ? 0.6f : 0.3f;

        if (rng.NextDouble() > baseChance)
            return null;

        return candidates[rng.Next(candidates.Count)];
    }

    /// <summary>
    /// When the head is severed, find and return the brain organ for immediate destruction.
    /// </summary>
    public BodyPartComponent? FindBrainOrgan(
        BodyPartComponent headPart,
        IReadOnlyList<BodyPartComponent> allBodyParts)
    {
        if (headPart.PartType != BodyPartType.Head)
            return null;

        foreach (var organId in headPart.ChildOrganIds)
        {
            for (int i = 0; i < allBodyParts.Count; i++)
            {
                if (allBodyParts[i].ComponentId.Value == organId
                    && allBodyParts[i].PartType == BodyPartType.Brain)
                {
                    return allBodyParts[i];
                }
            }
        }

        return null;
    }
}

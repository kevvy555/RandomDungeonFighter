using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// Computes a <see cref="GripAssessment"/> from a creature's stats, hand body parts,
/// and held weapon. Encapsulates the bridge between equipment state and the animation system.
/// </summary>
public sealed class GripAssessmentService
{
    private readonly GripCalculator _gripCalculator = new();

    /// <summary>
    /// Computes grip assessment for a creature holding a single weapon.
    /// Returns <see langword="null"/> if the creature has no usable hands or no weapon.
    /// </summary>
    /// <param name="creature">The creature whose grip to assess.</param>
    /// <param name="weapon">The weapon currently held, or <see langword="null"/> if unarmed.</param>
    /// <returns>A grip assessment, or <see langword="null"/> if no grip applies.</returns>
    public GripAssessment? Assess(CreatureEntity creature, ItemInstance? weapon)
    {
        if (weapon is null)
            return null;

        var hands = GetUsableHands(creature);
        if (hands.Count == 0)
            return null;

        float weaponMass = ComputeWeaponMass(weapon);
        var style = _gripCalculator.DetermineGrip(creature, hands, weaponMass);

        if (style == GripStyle.None)
            return null;

        var assignments = _gripCalculator.AssignGrips(creature, hands, 1, style);
        var participatingIndexes = new List<int>(assignments.Count);
        foreach (var (hand, _) in assignments)
        {
            participatingIndexes.Add(hand.SideIndex);
        }

        var dominantSide = creature.ResolveDominantParticipatingHandSideIndex(participatingIndexes);

        return new GripAssessment
        {
            Style = style,
            ParticipatingHandSideIndexes = participatingIndexes,
            DominantParticipatingHandSideIndex = dominantSide
        };
    }

    /// <summary>
    /// Computes grip assessment for a creature wielding multiple weapons.
    /// </summary>
    public GripAssessment? AssessMultiWeapon(
        CreatureEntity creature,
        IReadOnlyList<ItemInstance> weapons)
    {
        if (weapons.Count == 0)
            return null;

        if (weapons.Count == 1)
            return Assess(creature, weapons[0]);

        var hands = GetUsableHands(creature);
        if (hands.Count == 0)
            return null;

        var masses = weapons.Select(ComputeWeaponMass).ToList();
        var style = _gripCalculator.DetermineMultiWeaponGrip(creature, hands, masses);

        if (style == GripStyle.None)
            return null;

        var assignments = _gripCalculator.AssignGrips(creature, hands, weapons.Count, style);
        var participatingIndexes = new List<int>(assignments.Count);
        foreach (var (hand, _) in assignments)
        {
            participatingIndexes.Add(hand.SideIndex);
        }

        var dominantSide = creature.ResolveDominantParticipatingHandSideIndex(participatingIndexes);

        return new GripAssessment
        {
            Style = style,
            ParticipatingHandSideIndexes = participatingIndexes,
            DominantParticipatingHandSideIndex = dominantSide
        };
    }

    private static List<BodyPartComponent> GetUsableHands(CreatureEntity creature)
    {
        var hands = new List<BodyPartComponent>();
        foreach (var part in creature.BodyParts)
        {
            if (part.PartType == BodyPartType.Hand && !part.IsSevered)
                hands.Add(part);
        }
        return hands;
    }

    private static float ComputeWeaponMass(ItemInstance weapon)
    {
        double total = 0.0;
        foreach (var part in weapon.Parts.Values)
        {
            total += part.Mass;
        }

        // Floor at a small positive value so grip calculation never sees zero mass
        return (float)System.Math.Max(total, 0.01);
    }
}

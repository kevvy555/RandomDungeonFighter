using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// Computes a <see cref="GripAssessment"/> from a creature's stats, hand body parts,
/// and held weapon. Encapsulates the bridge between equipment state and the animation system.
/// </summary>
public sealed class GripAssessmentService(Func<DefinitionId,double>? density=null,
    Func<ItemInstance,double>? resolveWeaponMass=null)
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

        return new GripAssessment
        {
            Style = style,
            ParticipatingHandSideIndexes = participatingIndexes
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

        return new GripAssessment
        {
            Style = style,
            ParticipatingHandSideIndexes = participatingIndexes
        };
    }

    /// <summary>Resolve the existing grip rules against actually equipped item and component IDs.
    /// The result is an assessment, not a command to move equipment between hands.</summary>
    public EquippedGripAssessment? AssessEquipped(CreatureEntity creature, Func<EntityId, ItemInstance?> resolveItem)
    {
        var hands = GetUsableHands(creature);
        var held = hands.Where(h => h.HeldItemId.HasValue)
            .Select(h => (Hand: h, Item: resolveItem(h.HeldItemId!.Value)))
            .Where(h => h.Item is not null && h.Item.ItemId == h.Hand.HeldItemId &&
                h.Item.LifecycleState!=ItemLifecycleState.Broken&&h.Item.PhysicalLifecycleState!=Items.LifecycleState.Destroyed)
            .DistinctBy(h => h.Item!.ItemId).ToArray();
        if (held.Length == 0) return null;

        var weapons = held.Select(h => h.Item!).ToArray();
        var holders = held.Select(h => h.Hand).ToArray();
        if (held.Length > 1)
        {
            var multi = _gripCalculator.DetermineMultiWeaponGrip(creature, holders,
                weapons.Select(ComputeWeaponMass).ToArray());
            if (multi is GripStyle.DualWield or GripStyle.TripleWield)
                return ToEquipped(creature, holders, held.Length, multi);
        }

        // First recorded weapon is the main weapon. Never recruit a hand
        // occupied by a different item as a supporting grip.
        var first = held[0];
        var available = new[] { first.Hand }.Concat(hands.Where(h =>
            !ReferenceEquals(h, first.Hand) &&
            (h.HeldItemId is null || h.HeldItemId == first.Item!.ItemId))).ToArray();
        var style = _gripCalculator.DetermineGrip(creature, available, ComputeWeaponMass(first.Item!));
        return style == GripStyle.None ? null : ToEquipped(creature, available, 1, style);
    }

    /// <summary>Unarmed animation uses an available recorded hand, not a synthetic weapon.</summary>
    public EquippedGripAssessment? AssessUnarmed(CreatureEntity creature)
    {
        var hand=GetUsableHands(creature).FirstOrDefault(h=>h.HeldItemId is null);
        return hand is null?null:new(GripStyle.OneHandLight,new[]{hand.ComponentId});
    }

    public static bool Matches(EquippedGripAssessment? expected,EquippedGripAssessment? current) =>
        expected is null?current is null:current is not null&&expected.Style==current.Style&&
        expected.ParticipatingHandIds.SequenceEqual(current.ParticipatingHandIds);

    private EquippedGripAssessment ToEquipped(CreatureEntity creature, IReadOnlyList<BodyPartComponent> hands,
        int weaponCount, GripStyle style) => new(style,
        _gripCalculator.AssignGrips(creature, hands, weaponCount, style)
            .Select(assignment => assignment.Hand.ComponentId).ToArray());

    private static List<BodyPartComponent> GetUsableHands(CreatureEntity creature)
    {
        var hands = new List<BodyPartComponent>();
        var detached = creature.BodyParts.Any(p => p.IsSevered)
            ? CreatureRigLayout.Build(creature.BodyParts).GetDetachedPartIds() : null;
        foreach (var part in creature.BodyParts)
        {
            if (part.PartType == BodyPartType.Hand && !part.IsSevered &&
                detached?.Contains(part.ComponentId) != true)
                hands.Add(part);
        }
        return hands;
    }

    private float ComputeWeaponMass(ItemInstance weapon)
    {
        // Hosts with authoritative derived item stats use the same mass as combat handling.
        // Legacy catalogue dimensions are not physical metres and cannot be multiplied by density.
        if (resolveWeaponMass is not null)
            return (float)Math.Max(resolveWeaponMass(weapon), .01);
        double total = 0.0;
        foreach (var part in weapon.Parts.Values)
        {
            total += part.HasDensityResolver||density is null?part.Mass:part.Volume*density(part.MaterialId);
        }

        // Floor at a small positive value so grip calculation never sees zero mass
        return (float)System.Math.Max(total, 0.01);
    }
}

namespace RandomDungeonFighter.CoreGameEngine.Animation;

using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// Determines how a creature should grip weapons based on strength, hand count, and weapon properties.
/// Supports multi-weapon and multi-armed scenarios.
/// </summary>
public sealed class GripCalculator
{
    /// <summary>
    /// Determines the appropriate grip style for a single weapon based on creature stats and weapon properties.
    /// </summary>
    /// <param name="stats">The creature's stats (strength, dexterity, etc.).</param>
    /// <param name="hands">Available hands for gripping.</param>
    /// <param name="weaponMass">The mass of the weapon in kg.</param>
    /// <returns>The recommended grip style.</returns>
    public GripStyle DetermineGrip(
        ICreatureStats stats,
        IReadOnlyList<BodyPartComponent> hands,
        float weaponMass)
    {
        if (hands.Count == 0)
            return GripStyle.None;

        var handCount = hands.Count;
        var strength = stats.Strength;

        // Calculate effective carry capacity per hand
        // Formula: Base strength provides lifting capacity, scaled by a factor
        var carryCapacityPerHand = strength * 2.0f; // Example: Strength 10 = 20 units per hand

        // Determine mass thresholds for one-handed grips
        var lightThreshold = carryCapacityPerHand * 0.3f;
        var mediumThreshold = carryCapacityPerHand * 0.7f;
        var heavyThreshold = carryCapacityPerHand;

        // One-handed options
        if (weaponMass <= lightThreshold)
            return GripStyle.OneHandLight;

        if (weaponMass <= mediumThreshold)
            return GripStyle.OneHandMedium;

        if (weaponMass <= heavyThreshold)
            return GripStyle.OneHandHeavy;

        // Too heavy for one hand, need two hands
        if (handCount >= 2)
        {
            var twoHandCapacity = carryCapacityPerHand * 2.0f;
            var twoHandLightThreshold = twoHandCapacity * 0.7f;

            if (weaponMass <= twoHandLightThreshold)
                return GripStyle.TwoHandLight;

            if (weaponMass <= twoHandCapacity)
                return GripStyle.TwoHandHeavy;
        }

        // Weapon is too heavy even for two hands
        return GripStyle.None;
    }

    /// <summary>
    /// Assigns grip strength distribution across multiple hands for a given grip style.
    /// Used to determine animation timing and participation level for each hand.
    /// </summary>
    /// <param name="stats">The creature's stats.</param>
    /// <param name="hands">Available hands for gripping.</param>
    /// <param name="weaponCount">The number of weapons being wielded.</param>
    /// <param name="style">The grip style to use.</param>
    /// <returns>A list of hand-grip assignments with normalized grip strength values (0.0 to 1.0).</returns>
    public IReadOnlyList<(BodyPartComponent Hand, float GripStrength)> AssignGrips(
        ICreatureStats stats,
        IReadOnlyList<BodyPartComponent> hands,
        int weaponCount,
        GripStyle style)
    {
        var assignments = new List<(BodyPartComponent, float)>();

        if (hands.Count == 0)
            return assignments;

        switch (style)
        {
            case GripStyle.None:
                // No weapon, no grips
                break;

            case GripStyle.OneHandLight:
            case GripStyle.OneHandMedium:
            case GripStyle.OneHandHeavy:
                // Single hand, full grip
                assignments.Add((hands[0], 1.0f));
                break;

            case GripStyle.TwoHandLight:
            case GripStyle.TwoHandHeavy:
                // Two hands: dominant hand (60%) + support hand (40%)
                if (hands.Count >= 2)
                {
                    assignments.Add((hands[0], 0.6f)); // Dominant hand
                    assignments.Add((hands[1], 0.4f)); // Support hand
                }
                else if (hands.Count == 1)
                {
                    // Fallback to one hand if only one available
                    assignments.Add((hands[0], 1.0f));
                }
                break;

            case GripStyle.DualWield:
                // Two hands, two weapons, equal grip
                if (hands.Count >= 2 && weaponCount >= 2)
                {
                    assignments.Add((hands[0], 1.0f)); // Right hand
                    assignments.Add((hands[1], 1.0f)); // Left hand
                }
                else if (hands.Count >= 1 && weaponCount >= 1)
                {
                    // Fallback to one hand if limited hands
                    assignments.Add((hands[0], 1.0f));
                }
                break;

            case GripStyle.TripleWield:
                // Three or more hands, equal grip distribution
                int handLimit = Math.Min(weaponCount, hands.Count);
                for (int i = 0; i < handLimit; i++)
                {
                    assignments.Add((hands[i], 1.0f));
                }
                break;
        }

        return assignments;
    }

    /// <summary>
    /// Determines the appropriate grip style when wielding multiple weapons.
    /// </summary>
    /// <param name="stats">The creature's stats.</param>
    /// <param name="hands">Available hands for gripping.</param>
    /// <param name="weaponMasses">The masses of the weapons to wield.</param>
    /// <returns>The recommended multi-weapon grip style.</returns>
    public GripStyle DetermineMultiWeaponGrip(
        ICreatureStats stats,
        IReadOnlyList<BodyPartComponent> hands,
        IReadOnlyList<float> weaponMasses)
    {
        if (weaponMasses.Count == 0 || hands.Count == 0)
            return GripStyle.None;

        if (weaponMasses.Count == 1)
        {
            // Single weapon: delegate to single-weapon logic
            return DetermineGrip(stats, hands, weaponMasses[0]);
        }

        // Multiple weapons: check if all are light enough for dual/triple wield
        var strength = stats.Strength;
        var carryCapacityPerHand = strength * 2.0f;
        var lightThreshold = carryCapacityPerHand * 0.3f;

        bool allLight = weaponMasses.All(m => m <= lightThreshold);

        if (weaponMasses.Count == 2 && hands.Count >= 2 && allLight)
            return GripStyle.DualWield;

        if (weaponMasses.Count >= 3 && hands.Count >= 3 && allLight)
            return GripStyle.TripleWield;

        // Weapons are too heavy or not enough hands: fallback to single weapon
        return DetermineGrip(stats, hands, weaponMasses[0]);
    }
}

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// Defines how a creature grips and wields weapons or tools.
/// Determines animation style and hand participation for attack animations.
/// </summary>
public enum GripStyle
{
    /// <summary>
    /// No weapon held (unarmed combat: punches, kicks, headbutts).
    /// </summary>
    None,

    /// <summary>
    /// Light one-handed grip (daggers, wands, small tools).
    /// Fast swing arc, low mass weapon.
    /// </summary>
    OneHandLight,

    /// <summary>
    /// Medium one-handed grip (swords, axes, maces).
    /// Moderate swing arc, balanced weapon.
    /// </summary>
    OneHandMedium,

    /// <summary>
    /// Heavy one-handed grip (mauls, war hammers).
    /// Large swing arc, high mass weapon (requires high strength).
    /// </summary>
    OneHandHeavy,

    /// <summary>
    /// Light two-handed grip (staffs, spears, light bows).
    /// Both hands participate, synchronized motion.
    /// </summary>
    TwoHandLight,

    /// <summary>
    /// Heavy two-handed grip (greatswords, war hammers, heavy crossbows).
    /// Both hands participate, slower windup, larger follow-through.
    /// </summary>
    TwoHandHeavy,

    /// <summary>
    /// Dual wield: two weapons in two hands (daggers, short swords).
    /// Alternating or synchronized strikes.
    /// </summary>
    DualWield,

    /// <summary>
    /// Triple wield or more (multi-armed species with 3+ weapons).
    /// Complex coordinated strikes.
    /// </summary>
    TripleWield
}

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// The result of a grip assessment for a creature wielding a weapon.
/// Captures the resolved grip style and which hand side indexes participate.
/// </summary>
public sealed record GripAssessment
{
    /// <summary>
    /// The determined grip style (e.g., OneHandMedium, TwoHandHeavy, DualWield).
    /// </summary>
    public required GripStyle Style { get; init; }

    /// <summary>
    /// The side indexes of hands participating in the grip.
    /// For example, [1] for right-hand one-handed, [0, 1] for two-handed,
    /// [0, 1, 2] for triple-wield on a multi-armed creature.
    /// </summary>
    public required IReadOnlyList<int> ParticipatingHandSideIndexes { get; init; }

    /// <summary>
    /// Dominant hand side index selected from <see cref="ParticipatingHandSideIndexes"/>.
    /// This drives authoritative weapon hold orientation for animation and collision.
    /// </summary>
    public int DominantParticipatingHandSideIndex { get; init; }
}

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// The atomic spatial unit of the universe. Holds its address, lifecycle state,
/// derived seed, and optionally generated content (v4 req 3.2, 6.1–6.5).
/// </summary>
public sealed class Segment
{
    /// <summary>Position of this segment in the universal grid.</summary>
    public SegmentAddress Address { get; }

    /// <summary>Current lifecycle state.</summary>
    public SegmentState State { get; internal set; }

    /// <summary>Deterministic seed derived from the master seed and this segment's address.</summary>
    public int DerivedSeed { get; }

    /// <summary>
    /// Generated content. Null when <see cref="State"/> is <see cref="SegmentState.Stub"/>.
    /// </summary>
    public ISegmentContent? Content { get; internal set; }

    /// <summary>Resident derived physical view; independent of the temporary legacy projection.</summary>
    public ISegmentVolume? PhysicalVolume { get; internal set; }

    /// <summary>
    /// Tracks whether the content has been modified by gameplay since generation.
    /// Modified segments must be persisted; unmodified ones can be regenerated from seed.
    /// </summary>
    public bool IsModified { get; set; }

    public Segment(SegmentAddress address, int derivedSeed)
    {
        Address = address;
        DerivedSeed = derivedSeed;
        State = SegmentState.Stub;
    }

    public override string ToString() => $"Segment {Address} [{State}]";
}

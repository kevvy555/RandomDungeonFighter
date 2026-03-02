namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Content for a solid-rock segment (default for CelestialBody regions).
/// Contains no rooms, passages, or entities — just inert rock.
/// </summary>
public sealed class RockSegmentContent : ISegmentContent
{
    public int SegmentSizeTiles { get; }
    public int DerivedSeed { get; }

    public RockSegmentContent(int segmentSizeTiles, int derivedSeed)
    {
        SegmentSizeTiles = segmentSizeTiles;
        DerivedSeed = derivedSeed;
    }
}

/// <summary>
/// Generates solid-rock content for segments that belong to a CelestialBody
/// but have no more specific sub-region (v4 req — non-dungeon = solid rock).
/// </summary>
public sealed class RockContentProvider : ISegmentContentProvider
{
    private readonly int _segmentSizeTiles;

    public RockContentProvider(int segmentSizeTiles)
    {
        _segmentSizeTiles = segmentSizeTiles;
    }

    public ISegmentContent Generate(Segment segment, BorderConstraints? borders)
    {
        return new RockSegmentContent(_segmentSizeTiles, segment.DerivedSeed);
    }
}

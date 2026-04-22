namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Lifecycle state of a segment (v4 req 6.3).
/// </summary>
public enum SegmentState
{
    /// <summary>Metadata and seed only. No terrain in memory.</summary>
    Stub,

    /// <summary>Terrain and tile data exist in memory.</summary>
    Generated,

    /// <summary>Currently simulated and rendered.</summary>
    Active,

    /// <summary>In memory but not simulated. May be evicted.</summary>
    Suspended
}

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Base material kind used by the compositional generation pipeline.
/// Regions paint these values into a <see cref="SegmentTileBuffer"/> during
/// the outermost-to-innermost painter's algorithm pass.
/// </summary>
public enum SegmentTileKind : byte
{
    /// <summary>Empty void — outside any celestial body.</summary>
    Space = 0,

    /// <summary>Solid rock — inside a celestial body but not carved.</summary>
    Rock = 1,

    /// <summary>Carved / walkable — opened by a dungeon or surface feature.</summary>
    Open = 2,
}

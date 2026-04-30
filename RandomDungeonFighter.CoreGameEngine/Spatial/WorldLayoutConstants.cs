namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Converts item / part definition lengths (metres, same as <see cref="RandomDungeonFighter.CoreGameEngine.Physical.PhysicalBase"/>) to world tiles
/// for reach, melee hitboxes, and layout that is expressed in dungeon tiles.
/// </summary>
public static class WorldLayoutConstants
{
    /// <summary>Metres along one world tile edge for definition length to tile conversion (e.g. 0.5 m per tile).</summary>
    public const float DefinitionMetresPerWorldTile = 0.5f;
}

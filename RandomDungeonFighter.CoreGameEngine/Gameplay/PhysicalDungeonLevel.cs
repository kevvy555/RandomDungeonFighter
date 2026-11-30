using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Resolve actual structure membership, not the nearest projected Z slice.
/// The existing generator records dungeon and level indices on every room,
/// corridor, junction and doorway structure.</summary>
public static class PhysicalDungeonLevel
{
    public static SphereDungeonLayout.LevelInfo? Resolve(CelestialBodyState body, VoxelAddress cell, int size)
    {
        if (body.DungeonLayout is not { } layout) return null;
        var (x, y, z) = cell.ToAbsolute(size);
        if (!body.IsDug(x, y, z)) return null;
        var id = body.Metadata.GetStructureId(x, y, z);
        var structure = body.Structures.GetStructureInfo(id);
        if (structure is null) return null;
        var dungeon = ReadIndex(structure, "Dungeon Index");
        var level = ReadIndex(structure, "Level Index");
        if (dungeon is null || level is null) return null;
        var matches = layout.Levels.Where(l => l.DungeonIndex == dungeon &&
            l.Index == level && l.AbsZ == z).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }

    private static int? ReadIndex(StructureDisplayInfo structure, string label)
    {
        foreach (var property in structure.Properties)
            if (property.Label == label && int.TryParse(property.Value, out var index))
                return index;
        return null;
    }
}

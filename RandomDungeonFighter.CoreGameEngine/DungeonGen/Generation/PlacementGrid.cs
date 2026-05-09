using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;

/// <summary>
/// Fast 2D overlap detection for placed dungeon structures on a single Z-level.
/// Uses a spatial hash grid to check whether a footprint of tiles is free before
/// committing a structure. Each occupied cell records the structure ID that
/// claimed it so clearance queries can exclude the structure's own tiles.
/// </summary>
public sealed class PlacementGrid
{
    private readonly Dictionary<(long X, long Y), int> _occupied = [];
    private readonly Dictionary<int, int> _structureParents = [];
    private readonly int _minimumStructureSpacing;

    public PlacementGrid(int minimumStructureSpacing)
    {
        _minimumStructureSpacing = minimumStructureSpacing;
    }

    /// <summary>Number of occupied cells.</summary>
    public int Count => _occupied.Count;

    /// <summary>Returns true if the cell is occupied by any structure.</summary>
    public bool IsOccupied(long x, long y) => _occupied.ContainsKey((x, y));

    /// <summary>
    /// Registers a parent–child relationship so that <see cref="CanPlace"/>
    /// can automatically exclude sibling structures (children of the same parent)
    /// from the spacing margin check.
    /// </summary>
    public void RegisterParent(int structureId, int parentId)
    {
        if (parentId >= 0) _structureParents[structureId] = parentId;
    }

    /// <summary>
    /// Checks whether a rectangular footprint (with required spacing margin)
    /// is free. Returns true if placement is allowed.
    /// </summary>
    public bool CanPlace(long minX, long minY, long maxX, long maxY)
    {
        var margin = _minimumStructureSpacing;
        for (var y = minY - margin; y <= maxY + margin; y++)
        for (var x = minX - margin; x <= maxX + margin; x++)
        {
            if (_occupied.ContainsKey((x, y)))
                return false;
        }
        return true;
    }

    /// <summary>
    /// Checks whether a rectangular footprint (with required spacing margin)
    /// is free, ignoring cells owned by <paramref name="excludeStructureId"/>
    /// or any sibling (structure sharing the same parent).
    /// Inside the footprint itself, only the immediate parent may overlap to
    /// prevent structures from landing on top of each other.
    /// </summary>
    public bool CanPlace(long minX, long minY, long maxX, long maxY, int excludeStructureId)
    {
        var margin = _minimumStructureSpacing;
        for (var y = minY - margin; y <= maxY + margin; y++)
        for (var x = minX - margin; x <= maxX + margin; x++)
        {
            if (!_occupied.TryGetValue((x, y), out var owner))
                continue;

            // Inside the footprint: only the immediate parent may overlap
            if (x >= minX && x <= maxX && y >= minY && y <= maxY)
            {
                if (owner != excludeStructureId)
                    return false;
                continue;
            }

            // Margin zone: parent and siblings excluded
            if (owner != excludeStructureId
                && !IsChildOf(owner, excludeStructureId))
                return false;
        }
        return true;
    }

    /// <summary>
    /// Checks whether a rectangular footprint (with required spacing margin)
    /// is free. Inside the footprint itself, only the immediate parent
    /// (<paramref name="excludeId1"/>) may overlap — this prevents rooms and
    /// corridors from landing on top of each other through grandparent or
    /// sibling exclusions. In the margin zone, the full exclusion set applies:
    /// <paramref name="excludeId1"/>, <paramref name="excludeId2"/>, siblings
    /// (children of excludeId1), and uncles (children of excludeId2).
    /// </summary>
    public bool CanPlace(long minX, long minY, long maxX, long maxY, int excludeId1, int excludeId2)
    {
        var margin = _minimumStructureSpacing;
        for (var y = minY - margin; y <= maxY + margin; y++)
        for (var x = minX - margin; x <= maxX + margin; x++)
        {
            if (!_occupied.TryGetValue((x, y), out var owner))
                continue;

            // Inside the footprint: only the immediate parent may overlap
            if (x >= minX && x <= maxX && y >= minY && y <= maxY)
            {
                if (owner != excludeId1)
                    return false;
                continue;
            }

            // Margin zone: full exclusion set applies
            if (owner != excludeId1
                && owner != excludeId2
                && !IsChildOf(owner, excludeId1)
                && !IsChildOf(owner, excludeId2))
                return false;
        }
        return true;
    }

    /// <summary>
    /// Marks a rectangular region as occupied by <paramref name="structureId"/>.
    /// </summary>
    public void Occupy(long minX, long minY, long maxX, long maxY, int structureId)
    {
        for (var y = minY; y <= maxY; y++)
        for (var x = minX; x <= maxX; x++)
            _occupied[(x, y)] = structureId;
    }

    /// <summary>
    /// Marks a single cell as occupied.
    /// </summary>
    public void Occupy(long x, long y, int structureId)
    {
        _occupied[(x, y)] = structureId;
    }

    /// <summary>
    /// Removes occupied cells in the given rectangular region.
    /// </summary>
    public void Unoccupy(long minX, long minY, long maxX, long maxY)
    {
        for (var y = minY; y <= maxY; y++)
        for (var x = minX; x <= maxX; x++)
            _occupied.Remove((x, y));
    }

    /// <summary>
    /// Marks a set of individual cells as occupied.
    /// </summary>
    public void Occupy(IEnumerable<(long X, long Y)> cells, int structureId)
    {
        foreach (var (x, y) in cells)
            _occupied[(x, y)] = structureId;
    }

    /// <summary>
    /// Returns true if <paramref name="structureId"/> is a child of
    /// <paramref name="parentId"/> (i.e. they are siblings of whatever
    /// structure is being placed).
    /// </summary>
    private bool IsChildOf(int structureId, int parentId)
    {
        return parentId >= 0
            && _structureParents.TryGetValue(structureId, out var p)
            && p == parentId;
    }

    /// <summary>
    /// Computes the axis-aligned bounding box of a corridor given its start
    /// position, direction, length and width.
    /// </summary>
    public static (long MinX, long MinY, long MaxX, long MaxY) CorridorBounds(
        long startX, long startY, int length, int width, CardinalDirection dir)
    {
        var halfLo = width / 2;           // tiles below/left of centre
        var halfHi = (width - 1) / 2;     // tiles above/right of centre (1 less for even widths)
        return dir switch
        {
            CardinalDirection.North => (startX - halfLo, startY - length + 1, startX + halfHi, startY),
            CardinalDirection.South => (startX - halfLo, startY, startX + halfHi, startY + length - 1),
            CardinalDirection.East  => (startX, startY - halfLo, startX + length - 1, startY + halfHi),
            CardinalDirection.West  => (startX - length + 1, startY - halfLo, startX, startY + halfHi),
            _ => (startX, startY, startX, startY)
        };
    }

    /// <summary>
    /// Computes the end position of a corridor (the centre of the far edge).
    /// </summary>
    public static (long X, long Y) CorridorEnd(
        long startX, long startY, int length, CardinalDirection dir)
    {
        return dir switch
        {
            CardinalDirection.North => (startX, startY - length + 1),
            CardinalDirection.South => (startX, startY + length - 1),
            CardinalDirection.East  => (startX + length - 1, startY),
            CardinalDirection.West  => (startX - length + 1, startY),
            _ => (startX, startY)
        };
    }

    /// <summary>
    /// Returns the opposite direction.
    /// </summary>
    public static CardinalDirection Opposite(CardinalDirection dir)
    {
        return dir switch
        {
            CardinalDirection.North => CardinalDirection.South,
            CardinalDirection.South => CardinalDirection.North,
            CardinalDirection.East  => CardinalDirection.West,
            CardinalDirection.West  => CardinalDirection.East,
            _ => dir
        };
    }

    /// <summary>
    /// Returns the direction 90° clockwise from <paramref name="dir"/>.
    /// </summary>
    public static CardinalDirection TurnRight(CardinalDirection dir)
    {
        return dir switch
        {
            CardinalDirection.North => CardinalDirection.East,
            CardinalDirection.East  => CardinalDirection.South,
            CardinalDirection.South => CardinalDirection.West,
            CardinalDirection.West  => CardinalDirection.North,
            _ => dir
        };
    }

    /// <summary>
    /// Returns the direction 90° counter-clockwise from <paramref name="dir"/>.
    /// </summary>
    public static CardinalDirection TurnLeft(CardinalDirection dir)
    {
        return dir switch
        {
            CardinalDirection.North => CardinalDirection.West,
            CardinalDirection.West  => CardinalDirection.South,
            CardinalDirection.South => CardinalDirection.East,
            CardinalDirection.East  => CardinalDirection.North,
            _ => dir
        };
    }

    /// <summary>
    /// Returns the output directions for a given junction type, relative to
    /// the <paramref name="incoming"/> direction (where the corridor entered).
    /// </summary>
    public static CardinalDirection[] GetJunctionOutputs(JunctionType type, CardinalDirection incoming)
    {
        var forward = Opposite(incoming);
        var right = TurnRight(forward);
        var left = TurnLeft(forward);

        return type switch
        {
            JunctionType.Cross => [forward, right, left],
            JunctionType.TJunction => [right, left],
            JunctionType.RightTurn => [right],
            JunctionType.LeftTurn => [left],
            JunctionType.CorridorToStairsTop => [],   // stairs are handled separately
            JunctionType.DeadEnd => [],
            JunctionType.DungeonEntranceStairs => [forward],
            JunctionType.RoomStairs => [],          // stairs inside room
            JunctionType.CorridorToStairsBottom => [forward],  // bottom landing grows the next level forward
            _ => []
        };
    }
}

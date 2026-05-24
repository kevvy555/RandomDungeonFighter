using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;

/// <summary>
/// Pure validation helpers for dungeon generation geometry and placement rules.
/// Used by <see cref="DungeonLevelGenerator"/> indirectly via <see cref="PlacementGrid"/>
/// and exercised directly by unit tests.
/// </summary>
public static class DungeonGenerationValidators
{
    /// <summary>Returns false when min/max bounds are inverted.</summary>
    public static bool IsValidFootprint(long minX, long minY, long maxX, long maxY) =>
        minX <= maxX && minY <= maxY;

    /// <summary>
    /// Verifies that <see cref="PlacementGrid.CorridorEnd"/> lies on the far edge of
    /// <see cref="PlacementGrid.CorridorBounds"/> for the given direction.
    /// </summary>
    public static bool CorridorEndLiesOnFarEdge(
        long startX, long startY, int length, int width, CardinalDirection dir)
    {
        if (length < 1 || width < 1)
            return false;

        var (minX, minY, maxX, maxY) = PlacementGrid.CorridorBounds(startX, startY, length, width, dir);
        if (!IsValidFootprint(minX, minY, maxX, maxY))
            return false;

        var (endX, endY) = PlacementGrid.CorridorEnd(startX, startY, length, dir);
        return dir switch
        {
            CardinalDirection.North => endX >= minX && endX <= maxX && endY == minY,
            CardinalDirection.South => endX >= minX && endX <= maxX && endY == maxY,
            CardinalDirection.East => endX == maxX && endY >= minY && endY <= maxY,
            CardinalDirection.West => endX == minX && endY >= minY && endY <= maxY,
            _ => false
        };
    }

    /// <summary>Returns true when <paramref name="a"/> and <paramref name="b"/> are opposites.</summary>
    public static bool AreOppositeDirections(CardinalDirection a, CardinalDirection b) =>
        PlacementGrid.Opposite(a) == b;

    /// <summary>
    /// Returns true when turning right then left returns to the original direction.
    /// </summary>
    public static bool TurnRightThenLeftReturnsOriginal(CardinalDirection dir) =>
        PlacementGrid.TurnLeft(PlacementGrid.TurnRight(dir)) == dir;

    /// <summary>
    /// Returns true when all junction outputs for the type are cardinal directions.
    /// </summary>
    public static bool JunctionOutputsAreCardinal(JunctionType type, CardinalDirection incoming)
    {
        var outputs = PlacementGrid.GetJunctionOutputs(type, incoming);
        foreach (var output in outputs)
        {
            if (output is not (CardinalDirection.North or CardinalDirection.South
                or CardinalDirection.East or CardinalDirection.West))
                return false;
        }
        return true;
    }

    /// <summary>
    /// Returns true when every occupied cell in <paramref name="occupied"/> is 4-connected
    /// (no disconnected islands).
    /// </summary>
    public static bool IsSimplyConnected(IReadOnlyDictionary<(long X, long Y), int> occupied)
    {
        if (occupied.Count == 0)
            return true;

        var visited = new HashSet<(long X, long Y)>();
        var stack = new Stack<(long X, long Y)>();

        using var enumerator = occupied.Keys.GetEnumerator();
        enumerator.MoveNext();
        stack.Push(enumerator.Current);

        while (stack.Count > 0)
        {
            var (x, y) = stack.Pop();
            if (!visited.Add((x, y)))
                continue;

            TryPush(x + 1, y);
            TryPush(x - 1, y);
            TryPush(x, y + 1);
            TryPush(x, y - 1);
        }

        return visited.Count == occupied.Count;

        void TryPush(long nx, long ny)
        {
            if (occupied.ContainsKey((nx, ny)))
                stack.Push((nx, ny));
        }
    }

    /// <summary>
    /// Returns true when a footprint with margin can be placed on an empty <see cref="PlacementGrid"/>.
    /// </summary>
    public static bool CanPlaceEmptyFootprint(PlacementGrid grid, long minX, long minY, long maxX, long maxY) =>
        IsValidFootprint(minX, minY, maxX, maxY) && grid.CanPlace(minX, minY, maxX, maxY);
}

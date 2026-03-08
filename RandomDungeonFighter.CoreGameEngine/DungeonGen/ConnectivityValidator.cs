using RandomDungeonFighter.CoreGameEngine.Spatial;
using System.Collections.Generic;

namespace RandomDungeonFighter.Application.DungeonGen;

/// <summary>
/// Validates that all dug tiles on a dungeon level are reachable from the
/// entrance via adjacent dug tiles (BFS flood fill). Returns the number of
/// unreachable tiles for diagnostic purposes. Does not modify the dig state.
/// </summary>
public static class ConnectivityValidator
{
    /// <summary>
    /// Counts the number of dug tiles on <paramref name="levelAbsZ"/> that
    /// are not reachable from (<paramref name="entranceAbsX"/>,
    /// <paramref name="entranceAbsY"/>) via BFS over adjacent dug tiles.
    /// </summary>
    public static int ValidateAndPatch(
        VoxelDigState digState,
        SphereDungeonLayout layout,
        long entranceAbsX, long entranceAbsY, long levelAbsZ,
        int segSize, SphereRegionShape sphere, SegmentAllocation allocation)
    {
        // Collect all dug tile positions on this Z level
        var dugTiles = new HashSet<(long X, long Y)>();
        foreach (var (x, y, z) in digState.DugPositions)
        {
            if (z == levelAbsZ)
                dugTiles.Add((x, y));
        }

        if (dugTiles.Count == 0) return 0;

        // BFS flood fill from entrance
        var visited = new HashSet<(long X, long Y)>();
        var frontier = new Queue<(long X, long Y)>();

        var start = (entranceAbsX, entranceAbsY);
        if (dugTiles.Contains(start))
        {
            frontier.Enqueue(start);
            visited.Add(start);
        }

        while (frontier.Count > 0)
        {
            var (cx, cy) = frontier.Dequeue();
            foreach (var (nx, ny) in new[] { (cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1) })
            {
                if (dugTiles.Contains((nx, ny)) && visited.Add((nx, ny)))
                    frontier.Enqueue((nx, ny));
            }
        }

        return dugTiles.Count - visited.Count;
    }
}

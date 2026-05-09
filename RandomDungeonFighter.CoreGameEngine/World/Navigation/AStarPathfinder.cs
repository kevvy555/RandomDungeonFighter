using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Navigation;

/// <summary>
/// Grid-based A* pathfinder that operates on the dungeon's dug-out voxel geometry.
/// Supports 4-directional movement on a single Z-level.
/// </summary>
public sealed class AStarPathfinder
{
    /// <summary>
    /// Maximum number of nodes expanded before the search is abandoned.
    /// Prevents runaway pathfinding from freezing the game.
    /// </summary>
    private const int MaxExpansions = 2000;

    private static readonly (int Dx, int Dy)[] Neighbors =
    [
        (1, 0), (-1, 0), (0, 1), (0, -1)
    ];

    /// <summary>
    /// Finds a path from <paramref name="startX"/>,<paramref name="startY"/> to
    /// <paramref name="goalX"/>,<paramref name="goalY"/> on the given Z-level.
    /// Returns an array of tile coordinates from start to goal (inclusive), or null if no path exists.
    /// </summary>
    /// <param name="geometry">Voxel geometry state (walkable = dug).</param>
    /// <param name="startX">Start tile X (absolute).</param>
    /// <param name="startY">Start tile Y (absolute).</param>
    /// <param name="goalX">Goal tile X (absolute).</param>
    /// <param name="goalY">Goal tile Y (absolute).</param>
    /// <param name="absZ">The absolute Z level to pathfind on.</param>
    /// <param name="excludeStairsAndShafts">When true, stair and shaft tiles are treated as impassable (for monsters).</param>
    /// <param name="isExtraBlocked">Optional callback that returns true if a tile should be treated as impassable (e.g. corpse stacks).</param>
    public static (int X, int Y)[]? FindPath(
        VoxelGeometryState geometry,
        int startX, int startY,
        int goalX, int goalY,
        long absZ,
        bool excludeStairsAndShafts = false,
        Func<int, int, bool>? isExtraBlocked = null)
    {
        if (startX == goalX && startY == goalY)
            return [(startX, startY)];

        // Quick bail if goal is not walkable
        if (!geometry.IsDug(goalX, goalY, absZ))
            return null;
        if (excludeStairsAndShafts && (geometry.IsStairs(goalX, goalY, absZ) || geometry.IsShaft(goalX, goalY, absZ)))
            return null;
        if (isExtraBlocked is not null && isExtraBlocked(goalX, goalY))
            return null;

        var open = new PriorityQueue<(int X, int Y), float>();
        var cameFrom = new Dictionary<(int, int), (int, int)>();
        var gScore = new Dictionary<(int, int), float>();

        var startKey = (startX, startY);
        var goalKey = (goalX, goalY);

        gScore[startKey] = 0;
        open.Enqueue((startX, startY), Heuristic(startX, startY, goalX, goalY));

        var expansions = 0;

        while (open.Count > 0 && expansions < MaxExpansions)
        {
            var current = open.Dequeue();
            var currentKey = (current.X, current.Y);
            expansions++;

            if (currentKey == goalKey)
                return ReconstructPath(cameFrom, currentKey);

            var currentG = gScore[currentKey];

            for (var i = 0; i < Neighbors.Length; i++)
            {
                var nx = current.X + Neighbors[i].Dx;
                var ny = current.Y + Neighbors[i].Dy;

                if (!geometry.IsDug(nx, ny, absZ))
                    continue;

                // Monsters cannot path through stairs or shafts (spec 2.9)
                if (excludeStairsAndShafts &&
                    (geometry.IsStairs(nx, ny, absZ) || geometry.IsShaft(nx, ny, absZ)))
                    continue;

                // Additional blocked tiles (e.g. corpse stacks ≥ 2, spec 2.15.5)
                if (isExtraBlocked is not null && isExtraBlocked(nx, ny))
                    continue;

                var neighborKey = (nx, ny);
                var tentativeG = currentG + 1f;

                if (gScore.TryGetValue(neighborKey, out var existingG) && tentativeG >= existingG)
                    continue;

                gScore[neighborKey] = tentativeG;
                cameFrom[neighborKey] = currentKey;

                var fScore = tentativeG + Heuristic(nx, ny, goalX, goalY);
                open.Enqueue((nx, ny), fScore);
            }
        }

        // No path found (or search exhausted)
        return null;
    }

    private static float Heuristic(int ax, int ay, int bx, int by)
        => Math.Abs(ax - bx) + Math.Abs(ay - by);

    private static (int X, int Y)[] ReconstructPath(
        Dictionary<(int, int), (int, int)> cameFrom,
        (int, int) current)
    {
        var path = new List<(int X, int Y)> { current };
        while (cameFrom.TryGetValue(current, out var prev))
        {
            path.Add(prev);
            current = prev;
        }

        path.Reverse();
        return path.ToArray();
    }
}

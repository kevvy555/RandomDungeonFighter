using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;

/// <summary>
/// Metadata describing a generated dungeon inside a celestial body sphere.
/// Used for debugging, minimap display, and diagnostics — not for rendering
/// (the <see cref="CelestialBodyState"/>
/// is the authoritative source for the underground rendering pipeline).
/// </summary>
public sealed class SphereDungeonLayout
{
    public enum RoomShape { Circle, Square, Rectangle, Polygon }

    public readonly record struct LevelInfo(int Index, long AbsZ, double WorldZ, double CrossSectionRadiusTiles, int DungeonIndex = 0);

    public readonly record struct RoomInfo(int Id, int LevelIndex, long CenterAbsX, long CenterAbsY, int RadiusTiles, RoomShape Shape, int DungeonIndex = 0);

    public readonly record struct CorridorInfo(int LevelIndex, long StartAbsX, long StartAbsY, int Length, int Width, CardinalDirection Direction, int DungeonIndex = 0);

    public readonly record struct JunctionInfo(int LevelIndex, long CenterAbsX, long CenterAbsY, int Size, JunctionType Type, int DungeonIndex = 0);

    public readonly record struct DoorInfo(int LevelIndex, long AbsX, long AbsY, int Width, CardinalDirection FaceDirection, int DungeonIndex = 0);

    public readonly record struct EntryInfo(long AbsX, long AbsY, long AbsZ, int DungeonIndex = 0);

    public readonly record struct DungeonInfo(int Index, int LevelCount, int RoomCount);

    public List<LevelInfo> Levels { get; } = [];

    public List<RoomInfo> Rooms { get; } = [];

    public List<CorridorInfo> Corridors { get; } = [];

    public List<JunctionInfo> Junctions { get; } = [];

    public List<DoorInfo> Doors { get; } = [];

    public List<EntryInfo> SurfaceEntries { get; } = [];

    public List<DungeonInfo> Dungeons { get; } = [];

    public List<SegmentAddress> AllocatedSegments { get; } = [];

    public int TotalVoxelsDug { get; set; }

    /// <summary>
    /// Resolves a player's absolute Z tile coordinate to the nearest dungeon level index.
    /// Returns -1 if there are no levels in the layout.
    /// </summary>
    public int ResolveLevelIndex(long playerAbsZ)
    {
        if (Levels.Count == 0) return -1;

        var bestIndex = Levels[0].Index;
        var bestDist = Math.Abs(playerAbsZ - Levels[0].AbsZ);

        for (var i = 1; i < Levels.Count; i++)
        {
            var dist = Math.Abs(playerAbsZ - Levels[i].AbsZ);
            if (dist < bestDist)
            {
                bestDist = dist;
                bestIndex = Levels[i].Index;
            }
        }

        return bestIndex;
    }

    /// <summary>
    /// Resolves a player's absolute Z tile coordinate to the nearest dungeon level's full info.
    /// Returns null if there are no levels in the layout.
    /// Unlike <see cref="ResolveLevelIndex"/>, this returns the complete <see cref="LevelInfo"/>
    /// including <see cref="LevelInfo.DungeonIndex"/>, which is globally unique per dungeon.
    /// </summary>
    public LevelInfo? ResolveLevelInfo(long playerAbsZ)
    {
        if (Levels.Count == 0) return null;

        var best = Levels[0];
        var bestDist = AbsDistanceSafe(playerAbsZ, best.AbsZ);

        for (var i = 1; i < Levels.Count; i++)
        {
            var dist = AbsDistanceSafe(playerAbsZ, Levels[i].AbsZ);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = Levels[i];
            }
        }

        return best;
    }

    /// <summary>
    /// Returns the absolute distance between two <see cref="long"/> values without risking
    /// <see cref="OverflowException"/> when the raw subtraction would overflow or when
    /// the result equals <see cref="long.MinValue"/> (which has no positive representation).
    /// </summary>
    private static long AbsDistanceSafe(long a, long b)
    {
        // Use unsigned arithmetic to avoid both subtraction overflow and Math.Abs(long.MinValue).
        ulong ua = (ulong)a;
        ulong ub = (ulong)b;
        ulong diff = ua >= ub ? ua - ub : ub - ua;
        // Cap at long.MaxValue so callers can safely compare as signed longs.
        return diff > (ulong)long.MaxValue ? long.MaxValue : (long)diff;
    }
}

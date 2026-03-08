using RandomDungeonFighter.CoreGameEngine.Spatial;
using System.Collections.Generic;

namespace RandomDungeonFighter.Application.DungeonGen;

/// <summary>
/// Metadata describing a generated dungeon inside a celestial body sphere.
/// Used for debugging, minimap display, and diagnostics — not for rendering
/// (the <see cref="RandomDungeonFighter.CoreGameEngine.Spatial.VoxelDigState"/>
/// is the authoritative source for the underground rendering pipeline).
/// </summary>
public sealed class SphereDungeonLayout
{
    public enum RoomShape { Circle, Square, Rectangle, Polygon }

    public readonly record struct LevelInfo(int Index, long AbsZ, double WorldZ, double CrossSectionRadiusTiles, int DungeonIndex = 0);

    public readonly record struct RoomInfo(int LevelIndex, long CenterAbsX, long CenterAbsY, int RadiusTiles, RoomShape Shape, int DungeonIndex = 0);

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
}

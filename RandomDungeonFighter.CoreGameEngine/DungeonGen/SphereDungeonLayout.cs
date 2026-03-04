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
    public enum RoomShape { Circle, Square, Rectangle }

    public readonly record struct LevelInfo(int Index, long AbsZ, double WorldZ, double CrossSectionRadiusTiles);

    public readonly record struct RoomInfo(int LevelIndex, long CenterAbsX, long CenterAbsY, int RadiusTiles, RoomShape Shape);

    public readonly record struct EntryInfo(long AbsX, long AbsY, long AbsZ);

    public List<LevelInfo> Levels { get; } = [];

    public List<RoomInfo> Rooms { get; } = [];

    public List<EntryInfo> SurfaceEntries { get; } = [];

    public int TotalVoxelsDug { get; set; }
}

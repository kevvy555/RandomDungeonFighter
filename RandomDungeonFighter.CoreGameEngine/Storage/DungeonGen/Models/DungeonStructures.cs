using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;

// ──────────────────────────────────────────────────────────────
//  Cardinal direction on the tile grid
// ──────────────────────────────────────────────────────────────

public enum CardinalDirection { North, East, South, West }

// ──────────────────────────────────────────────────────────────
//  Junction variants
// ──────────────────────────────────────────────────────────────

public enum JunctionType
{
    Cross,
    TJunction,
    RightTurn,
    LeftTurn,
    CorridorToStairsTop,
    DeadEnd,
    DungeonEntranceStairs,
    RoomStairs,
    CorridorToStairsBottom
}

// ──────────────────────────────────────────────────────────────
//  Corridor / Room metadata types (gameplay only, no effect on generation)
// ──────────────────────────────────────────────────────────────

public enum CorridorType { Standard, Trap, Decorated, Collapsed }

public enum RoomType { Normal, Treasure, Monster, Boss, Puzzle }

// ──────────────────────────────────────────────────────────────
//  Room shape (extends SphereDungeonLayout.RoomShape with Polygon)
// ──────────────────────────────────────────────────────────────

public enum DungeonRoomShape { Circle, Square, Rectangle, Polygon }

// ──────────────────────────────────────────────────────────────
//  Placed structures – immutable records describing what was generated
// ──────────────────────────────────────────────────────────────

/// <summary>
/// A corridor placed on the tile grid. Corridors are always straight and
/// axis-aligned. Start position is the first tile of the corridor along
/// <see cref="Direction"/>; length extends in that direction.
/// </summary>
public readonly record struct PlacedCorridor(
    int Id,
    int LevelIndex,
    int DungeonIndex,
    long StartAbsX,
    long StartAbsY,
    int Length,
    int Width,
    CardinalDirection Direction,
    CorridorType Type);

/// <summary>
/// A junction placed on the tile grid. Junctions are square and match
/// the width of the corridor they are linked to.
/// </summary>
public readonly record struct PlacedJunction(
    int Id,
    int LevelIndex,
    int DungeonIndex,
    long CenterAbsX,
    long CenterAbsY,
    int Size,
    JunctionType Type,
    CardinalDirection IncomingDirection);

/// <summary>
/// A room placed on the tile grid.
/// For polygons, <see cref="Vertices"/> contains the rasterised outline points.
/// <see cref="Footprint"/> stores the original tile offsets so door placement
/// uses the exact same shape (avoiding polygon RNG drift).
/// </summary>
public readonly record struct PlacedRoom(
    int Id,
    int LevelIndex,
    int DungeonIndex,
    long CenterAbsX,
    long CenterAbsY,
    int HalfWidth,
    int HalfHeight,
    DungeonRoomShape Shape,
    RoomType Type,
    IReadOnlyList<(int DX, int DY)>? Vertices,
    IReadOnlyList<(int DX, int DY)> Footprint);

/// <summary>
/// A door placed on the tile grid. Doors are 1 tile deep and
/// span <see cref="Width"/> tiles along the wall face.
/// </summary>
public readonly record struct PlacedDoor(
    int Id,
    int LevelIndex,
    int DungeonIndex,
    long AbsX,
    long AbsY,
    int Width,
    CardinalDirection FaceDirection);

/// <summary>
/// A staircase connecting two dungeon levels. The staircase descends
/// from <see cref="UpperAbsZ"/> to <see cref="LowerAbsZ"/> along a
/// single cardinal axis.
/// <see cref="Origin"/> records which <see cref="JunctionType"/> spawned
/// the stairs so the renderer can tint them accordingly.
/// </summary>
public readonly record struct PlacedStairs(
    int Id,
    int DungeonIndex,
    long StartAbsX,
    long StartAbsY,
    long UpperAbsZ,
    long LowerAbsZ,
    int Width,
    CardinalDirection Direction,
    JunctionType Origin = JunctionType.CorridorToStairsTop);

// ──────────────────────────────────────────────────────────────
//  Generation queue job
// ──────────────────────────────────────────────────────────────

public enum GenerationJobKind
{
    Corridor,
    JunctionOrRoom,
    RoomFromDoor,
    Stairs
}

/// <summary>
/// One pending work item in the generation stack. Contains the position
/// and direction from which the next structure should be grown, plus
/// the corridor width to propagate through junctions.
/// <see cref="ParentStructureId"/> is the structure that spawned this job
/// so that placement spacing checks can exclude it (corridors/junctions
/// originate adjacent to their parent and would otherwise always overlap).
/// <see cref="GrandparentStructureId"/> is the parent's parent, also
/// excluded from spacing checks to prevent the incoming corridor from
/// blocking lateral outputs at junctions.
/// </summary>
public readonly record struct GenerationJob(
    GenerationJobKind Kind,
    int LevelIndex,
    int DungeonIndex,
    long AbsX,
    long AbsY,
    CardinalDirection Direction,
    int CorridorWidth,
    int ParentStructureId = -1,
    int GrandparentStructureId = -1,
    JunctionType StairOrigin = JunctionType.CorridorToStairsTop);

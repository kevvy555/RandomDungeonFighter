using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;

/// <summary>
/// Assigns gameplay roles to rooms after geometric generation is complete.
/// For MVP, selects exactly one Boss room per dungeon (random room on the deepest level)
/// and marks all others as Normal.
/// </summary>
public static class RoomRoleAssigner
{
    /// <summary>
    /// Assigns a <see cref="RoomType"/> to every room in the given dungeon.
    /// Returns a dictionary keyed by <c>RoomInfo.Id</c> (which matches <c>PlacedRoom.Id</c>).
    /// </summary>
    /// <param name="rooms">All rooms in the layout.</param>
    /// <param name="levels">All levels in the layout.</param>
    /// <param name="dungeonIndex">The dungeon index to assign roles for.</param>
    /// <param name="rng">Seeded random for deterministic boss room selection.</param>
    /// <returns>Room roles keyed by room Id. Exactly one entry will be <see cref="RoomType.Boss"/>.</returns>
    public static Dictionary<int, RoomType> AssignRoles(
        IReadOnlyList<SphereDungeonLayout.RoomInfo> rooms,
        IReadOnlyList<SphereDungeonLayout.LevelInfo> levels,
        int dungeonIndex,
        Random rng)
    {
        var dungeonRooms = rooms
            .Where(r => r.DungeonIndex == dungeonIndex)
            .ToList();

        var dungeonLevels = levels
            .Where(l => l.DungeonIndex == dungeonIndex)
            .OrderByDescending(l => l.Index)
            .ToList();

        var roles = new Dictionary<int, RoomType>();

        if (dungeonRooms.Count == 0)
            return roles;

        // Find the boss room: random room on the deepest level that has rooms.
        // Walk upward from the deepest level if it has no rooms.
        int bossRoomId = -1;
        foreach (var level in dungeonLevels)
        {
            var roomsOnLevel = dungeonRooms
                .Where(r => r.LevelIndex == level.Index)
                .ToList();

            if (roomsOnLevel.Count > 0)
            {
                var chosen = roomsOnLevel[rng.Next(roomsOnLevel.Count)];
                bossRoomId = chosen.Id;
                break;
            }
        }

        // If no level had rooms (shouldn't happen), fall back to any room.
        if (bossRoomId < 0 && dungeonRooms.Count > 0)
            bossRoomId = dungeonRooms[rng.Next(dungeonRooms.Count)].Id;

        // Assign roles
        foreach (var room in dungeonRooms)
            roles[room.Id] = room.Id == bossRoomId ? RoomType.Boss : RoomType.Normal;

        return roles;
    }
}

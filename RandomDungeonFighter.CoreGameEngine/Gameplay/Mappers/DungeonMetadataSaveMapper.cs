using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Mappers;

/// <summary>Maps layout and progression metadata without modifying saved voxel geometry.</summary>
public static class DungeonMetadataSaveMapper
{
    public static DungeonLayoutSaveDto? CaptureLayout(SphereDungeonLayout? layout)
    {
        if (layout is null) return null;
        return new()
        {
            Levels = layout.Levels.ToList(), Rooms = layout.Rooms.ToList(),
            Corridors = layout.Corridors.ToList(), Junctions = layout.Junctions.ToList(),
            Doors = layout.Doors.ToList(), SurfaceEntries = layout.SurfaceEntries.ToList(),
            Dungeons = layout.Dungeons.ToList(), AllocatedSegments = layout.AllocatedSegments.ToList(),
            TotalVoxelsDug = layout.TotalVoxelsDug
        };
    }

    public static SphereDungeonLayout? RestoreLayout(DungeonLayoutSaveDto? dto)
    {
        if (dto is null) return null; // Older saves do not contain trustworthy layout metadata.
        var layout = new SphereDungeonLayout { TotalVoxelsDug = dto.TotalVoxelsDug };
        layout.Levels.AddRange(dto.Levels);
        layout.Rooms.AddRange(dto.Rooms);
        layout.Corridors.AddRange(dto.Corridors);
        layout.Junctions.AddRange(dto.Junctions);
        layout.Doors.AddRange(dto.Doors);
        layout.SurfaceEntries.AddRange(dto.SurfaceEntries);
        layout.Dungeons.AddRange(dto.Dungeons);
        layout.AllocatedSegments.AddRange(dto.AllocatedSegments);
        return layout;
    }

    public static DungeonScenarioSaveDto CaptureScenario(DungeonScenario scenario) => new()
    {
        DungeonIndex = scenario.DungeonIndex, DungeonName = scenario.DungeonName,
        Theme = scenario.Theme, Difficulty = scenario.Difficulty,
        ObjectiveType = scenario.Objective.Type, ObjectiveState = scenario.Objective.State,
        TargetRoomId = scenario.Objective.TargetRoomId,
        TargetMonsterId = scenario.Objective.TargetMonsterId?.Value,
        DisplayText = scenario.Objective.DisplayText, IsCompleted = scenario.IsCompleted,
        BossSpawned = scenario.BossSpawned, BossName = scenario.BossName,
        BossStrength = scenario.BossStrength,
        RoomRoles = scenario.RoomRoles.ToDictionary(kv => kv.Key, kv => kv.Value)
    };

    public static DungeonScenario RestoreScenario(DungeonScenarioSaveDto dto)
    {
        if (!Enum.IsDefined(dto.ObjectiveState) || !Enum.IsDefined(dto.ObjectiveType) ||
            !Enum.IsDefined(dto.Theme))
            throw new InvalidDataException("Invalid saved dungeon scenario.");
        var objective = new DungeonObjective(dto.ObjectiveType, dto.TargetRoomId, dto.DisplayText)
        {
            TargetMonsterId = dto.TargetMonsterId is { } id ? new EntityId(id) : null
        };
        if (dto.ObjectiveState != ObjectiveState.NotStarted) objective.Activate();
        if (dto.ObjectiveState == ObjectiveState.Completed) objective.Complete();
        var scenario = new DungeonScenario(dto.DungeonIndex, dto.DungeonName, dto.Theme,
            dto.Difficulty, objective, new Dictionary<int, RoomType>(dto.RoomRoles))
        {
            BossSpawned = dto.BossSpawned, BossName = dto.BossName, BossStrength = dto.BossStrength
        };
        if (dto.IsCompleted) scenario.MarkCompleted();
        return scenario;
    }

    public static void Restore(CelestialBodyStateDto dto, CelestialBodyState body)
    {
        body.DungeonLayout = RestoreLayout(dto.DungeonLayout);
        foreach (var scenario in dto.DungeonScenarios ?? new())
            body.DungeonScenarios.Add(scenario.DungeonIndex, RestoreScenario(scenario));
        foreach (var level in dto.PopulatedLevels ?? new())
            body.PopulatedLevels.Add((level.Dungeon, level.Level));
        foreach (var level in dto.PendingKeyLevels ?? new())
            body.PendingKeyLevels.Add((level.Dungeon, level.Level));
    }
}

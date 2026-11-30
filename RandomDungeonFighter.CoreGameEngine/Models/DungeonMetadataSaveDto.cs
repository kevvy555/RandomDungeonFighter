using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Models;

// Additive metadata only: the saved voxel geometry remains authoritative.
public sealed class DungeonLayoutSaveDto
{
    public List<SphereDungeonLayout.LevelInfo> Levels { get; set; } = new();
    public List<SphereDungeonLayout.RoomInfo> Rooms { get; set; } = new();
    public List<SphereDungeonLayout.CorridorInfo> Corridors { get; set; } = new();
    public List<SphereDungeonLayout.JunctionInfo> Junctions { get; set; } = new();
    public List<SphereDungeonLayout.DoorInfo> Doors { get; set; } = new();
    public List<SphereDungeonLayout.EntryInfo> SurfaceEntries { get; set; } = new();
    public List<SphereDungeonLayout.DungeonInfo> Dungeons { get; set; } = new();
    public List<SegmentAddress> AllocatedSegments { get; set; } = new();
    public int TotalVoxelsDug { get; set; }
}

public sealed record PopulatedLevelSaveDto(int Dungeon, int Level);

public sealed class DungeonScenarioSaveDto
{
    public int DungeonIndex { get; set; }
    public string DungeonName { get; set; } = "";
    public DungeonTheme Theme { get; set; }
    public int Difficulty { get; set; }
    public ObjectiveType ObjectiveType { get; set; }
    public ObjectiveState ObjectiveState { get; set; }
    public int TargetRoomId { get; set; }
    public Guid? TargetMonsterId { get; set; }
    public string DisplayText { get; set; } = "";
    public bool IsCompleted { get; set; }
    public bool BossSpawned { get; set; }
    public string? BossName { get; set; }
    public double BossStrength { get; set; }
    public Dictionary<int, RoomType> RoomRoles { get; set; } = new();
}

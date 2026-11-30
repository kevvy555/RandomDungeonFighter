using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Owns level entry, objective activation and monster population orchestration shared by presentations.</summary>
public sealed class DungeonPopulationCoordinator
{
    private int _activeDungeonIndex = -1;
    private readonly List<int> _enteredDungeonIndices = new();
    private (int Depth, int Dungeon)? _lastSpawnedLevel;

    public IReadOnlyList<int> EnteredDungeonIndices => _enteredDungeonIndices;

    public DungeonScenario? Activate(IReadOnlyDictionary<int, DungeonScenario> scenarios, int dungeonIndex)
    {
        if (dungeonIndex < 0 || !scenarios.TryGetValue(dungeonIndex, out var scenario))
            return null;

        if (_activeDungeonIndex != dungeonIndex)
        {
            _activeDungeonIndex = dungeonIndex;
            scenario.Objective.Activate();
            if (!_enteredDungeonIndices.Contains(dungeonIndex))
                _enteredDungeonIndices.Add(dungeonIndex);
        }
        return scenario;
    }

    public bool EnsureLevelPopulation(MonsterService monsters, CelestialBodyState body,
        SphereDungeonLayout layout, int depthLevel, int dungeonIndex,
        DungeonScenario? scenario, ItemStorageService? keyStorage)
    {
        if (_lastSpawnedLevel == (depthLevel, dungeonIndex))
            return false;

        _lastSpawnedLevel = (depthLevel, dungeonIndex);
        var bossRoom = FindBossRoom(scenario, layout, depthLevel);
        if (!monsters.RestoreFromDigState(body))
        {
            monsters.SpawnForLevel(layout.Rooms, layout.Corridors, depthLevel, bossRoom?.Id);
            if (keyStorage is not null)
                monsters.SpawnKeysForLevel(body, layout, depthLevel, keyStorage);
        }

        if (scenario is { BossSpawned: false, IsCompleted: false } && bossRoom.HasValue)
            monsters.SpawnBossForScenario(scenario, bossRoom.Value, depthLevel);

        return true;
    }

    public static SphereDungeonLayout.RoomInfo? FindBossRoom(DungeonScenario? scenario,
        SphereDungeonLayout layout, int depthLevel)
    {
        if (scenario is null)
            return null;

        // Preserve the legacy first boss-role selection and level restriction.
        foreach (var role in scenario.RoomRoles)
        {
            if (role.Value != RoomType.Boss)
                continue;
            foreach (var room in layout.Rooms)
                if (room.Id == role.Key && room.LevelIndex == depthLevel && room.DungeonIndex == scenario.DungeonIndex)
                    return room;
            break;
        }

        return null;
    }

    public static void AdvanceSwingTimers(IEnumerable<MonsterInstance> monsters, float deltaSeconds)
    {
        foreach (var monster in monsters)
            if (monster.SwingTimer > 0f)
                monster.SwingTimer = Math.Max(0f, monster.SwingTimer - deltaSeconds);
    }
}

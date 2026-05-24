using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Creatures.Monsters;

[TestFixture]
public sealed class MonsterSpawnerTest
{
    [Test]
    public void SpawnForLevel_empty_rooms_returns_empty_list()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        var defs = StubDefinitions.CreateStore();
        var spawner = new MonsterSpawner(store, defs, seed: 42);

        var spawned = spawner.SpawnForLevel(
            Array.Empty<SphereDungeonLayout.RoomInfo>(),
            Array.Empty<SphereDungeonLayout.CorridorInfo>(),
            depthLevel: 1,
            existingMonsters: Array.Empty<MonsterInstance>());

        Assert.That(spawned, Is.Empty);
    }

    [Test]
    public void SpawnForLevel_same_seed_is_deterministic_for_single_room()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        var defs = StubDefinitions.CreateStore();
        var room = new SphereDungeonLayout.RoomInfo(
            Id: 1,
            LevelIndex: 1,
            CenterAbsX: 100,
            CenterAbsY: 200,
            RadiusTiles: 5,
            Shape: SphereDungeonLayout.RoomShape.Circle,
            DungeonIndex: 0);

        var a = new MonsterSpawner(store, defs, seed: 777, maxMonstersPerRoom: 2)
            .SpawnForLevel(new[] { room }, Array.Empty<SphereDungeonLayout.CorridorInfo>(), 1, Array.Empty<MonsterInstance>());
        var b = new MonsterSpawner(store, defs, seed: 777, maxMonstersPerRoom: 2)
            .SpawnForLevel(new[] { room }, Array.Empty<SphereDungeonLayout.CorridorInfo>(), 1, Array.Empty<MonsterInstance>());

        Assert.That(a.Count, Is.EqualTo(b.Count));
        if (a.Count > 0)
            Assert.That(a[0].SpeciesId, Is.EqualTo(b[0].SpeciesId));
    }
}

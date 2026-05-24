using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Creatures.Monsters;

[TestFixture]
public sealed class MonsterServiceUpdateTest
{
    private static MonsterService CreateService(int seed = 77)
    {
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        return new MonsterService(speciesStore, StubDefinitions.CreateStore(), seed);
    }

    private static IReadOnlyList<SphereDungeonLayout.RoomInfo> MinimalRooms(int depthLevel) =>
    [
        new SphereDungeonLayout.RoomInfo(
            Id: 1,
            LevelIndex: depthLevel,
            CenterAbsX: 100,
            CenterAbsY: 100,
            RadiusTiles: 4,
            SphereDungeonLayout.RoomShape.Circle,
            DungeonIndex: 0),
    ];

    [Test]
    public void Update_with_no_monsters_returns_empty_attackers()
    {
        var service = CreateService();

        var attackers = service.Update(
            playerX: 0f,
            playerY: 0f,
            playerDepthLevel: 0,
            deltaTime: 0.05f,
            geometry: new VoxelGeometryState(),
            absZ: 0,
            playerHalfW: 0.35f,
            playerHalfD: 0.35f,
            playerAngleRad: 0f);

        Assert.That(attackers, Is.Empty);
    }

    [Test]
    public void Update_with_one_monster_far_away_stays_dormant()
    {
        var service = CreateService(seed: 99);
        service.SpawnForLevel(MinimalRooms(0), [], depthLevel: 0);
        if (service.Monsters.Count == 0)
        {
            service.LoadMonsters(
            [
                new MonsterInstance
                {
                    State = MonsterState.Alive,
                    DepthLevel = 0,
                    DungeonIndex = 0,
                    X = 200f,
                    Y = 200f,
                    SpeciesId = InitialSpeciesData.Human.Id,
                }
            ]);
        }

        var monster = service.Monsters.First(m => m.State == MonsterState.Alive);
        monster.X = 200f;
        monster.Y = 200f;
        monster.DepthLevel = 0;

        service.Update(0f, 0f, playerDepthLevel: 0, deltaTime: 0.05f, new VoxelGeometryState(), absZ: 0,
            playerHalfW: 0.35f, playerHalfD: 0.35f, playerAngleRad: 0f);

        Assert.That(monster.Tier, Is.EqualTo(SimulationTier.Dormant));
    }

    [Test]
    public void SpawnForLevel_with_minimal_rooms_may_add_monsters()
    {
        var service = CreateService(seed: 12345);
        var before = service.Monsters.Count;

        service.SpawnForLevel(MinimalRooms(0), [], depthLevel: 0);

        Assert.That(service.Monsters.Count, Is.GreaterThanOrEqualTo(before));
    }

    [Test]
    public void Update_with_one_monster_in_range_may_activate_tier()
    {
        var service = CreateService();
        var monster = new MonsterInstance
        {
            State = MonsterState.Alive,
            DepthLevel = 0,
            DungeonIndex = 0,
            X = 1f,
            Y = 0f,
            SpeciesId = InitialSpeciesData.Human.Id,
            AttackRange = 2f,
        };
        service.LoadMonsters([monster]);

        service.Update(0f, 0f, playerDepthLevel: 0, deltaTime: 0.05f, new VoxelGeometryState(), absZ: 0,
            playerHalfW: 0.35f, playerHalfD: 0.35f, playerAngleRad: 0f);

        Assert.That(monster.Tier, Is.EqualTo(SimulationTier.Full));
    }
}

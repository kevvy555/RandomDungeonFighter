using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Creatures.Monsters;

[TestFixture]
public sealed class MonsterServiceTest
{
    private static MonsterService CreateService(int seed = 42)
    {
        var defs = StubDefinitions.CreateStore();
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        return new MonsterService(speciesStore, defs, seed);
    }

    private static MonsterInstance CreateCorpse(float x, float y, int depth, bool active = true)
    {
        var corpse = new MonsterInstance
        {
            X = x,
            Y = y,
            DepthLevel = depth,
            State = MonsterState.Dead,
            IsActive = active,
            IsDead = true,
        };
        corpse.DeathState = new DeathState { IsDead = true, StackHeight = 1 };
        return corpse;
    }

    [Test]
    public void LoadDeadMonsters_rebuilds_corpse_stack_grid()
    {
        var service = CreateService();
        service.LoadDeadMonsters(
        [
            CreateCorpse(10, 10, depth: 0),
            CreateCorpse(10, 10, depth: 0),
            CreateCorpse(11, 10, depth: 0),
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(service.GetCorpseStackHeight(10, 10, 0), Is.EqualTo(2));
            Assert.That(service.IsCorpseStackBlocking(10, 10, 0), Is.True);
            Assert.That(service.GetCorpseStackHeight(11, 10, 0), Is.EqualTo(1));
            Assert.That(service.IsCorpseStackBlocking(11, 10, 0), Is.False);
        });
    }

    [Test]
    public void AddHitBurst_queues_and_clear_removes_requests()
    {
        var service = CreateService();
        service.AddHitBurst(1f, 2f, depthLevel: 0, dungeonIndex: 1,
            damageDealt: 5, targetMaxHealth: 20, bloodColorPacked: 0xFF112233);

        Assert.That(service.PendingHitBursts, Has.Count.EqualTo(1));
        var burst = service.PendingHitBursts[0];
        Assert.Multiple(() =>
        {
            Assert.That(burst.WorldX, Is.EqualTo(1f));
            Assert.That(burst.WorldY, Is.EqualTo(2f));
            Assert.That(burst.WoundType, Is.EqualTo(WoundSeverity.Cut));
            Assert.That(burst.BloodColorPacked, Is.EqualTo(0xFF112233));
        });

        service.ClearPendingHitBursts();
        Assert.That(service.PendingHitBursts, Is.Empty);
    }

    [Test]
    public void GetWeaponReach_without_weapon_uses_monster_attack_range()
    {
        var service = CreateService();
        var monster = new MonsterInstance { AttackRange = 2.75f };

        Assert.That(service.GetWeaponReach(monster), Is.EqualTo(2.75f).Within(1e-5f));
    }

    [Test]
    public void ResolveDropLocation_uses_callback_when_set()
    {
        var service = CreateService();
        service.ResolveDropLocation = () => PlacedLocationContext.Surface;

        var context = service.GetType()
            .GetMethod("BuildDropContext", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(service, [1f, 2f, 0, 0, "orc", 0L]);

        Assert.That(context, Is.Not.Null);
        var dropContext = (DropActorContext)context!;
        Assert.That(dropContext.Location, Is.EqualTo(PlacedLocationContext.Surface));
        Assert.That(dropContext.SourceSpeciesId, Is.EqualTo("orc"));
    }

    [Test]
    public void TryAttackNearestCorpse_returns_null_when_no_corpse_in_range()
    {
        var service = CreateService();
        service.LoadDeadMonsters([CreateCorpse(100, 100, depth: 0)]);

        var result = service.TryAttackNearestCorpse(0f, 0f, playerDepthLevel: 0, damage: 10);
        Assert.That(result, Is.Null);
    }

    [Test]
    public void TryAttackNearestCorpse_hits_nearest_corpse_in_range()
    {
        var service = CreateService();
        var near = CreateCorpse(1f, 0f, depth: 0);
        near.MaxHealth = 50;
        near.Health = 50;
        service.LoadDeadMonsters([near, CreateCorpse(5f, 0f, depth: 0)]);

        var hit = service.TryAttackNearestCorpse(0f, 0f, playerDepthLevel: 0, damage: 10, meleeRange: 3f);

        Assert.That(hit, Is.Not.Null);
        Assert.That(hit!.Value.Corpse, Is.SameAs(near));
        Assert.That(hit.Value.Corpse.DeathState!.HitCount, Is.EqualTo(1));
    }
}

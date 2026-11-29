using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class DungeonCombatCoordinatorTest
{
    [Test]
    public void DestroyedCorpseDropsResourcesOnlyOnce()
    {
        var corpse = new MonsterInstance();
        var resource = new ResourceChunkEntity { Id = EntityId.New(), IsActive = false };
        corpse.AddResourceChunk(resource);
        var body = new CelestialBodyState();
        var hit = new MonsterService.AttackCorpseResult(corpse, 10, 10, 20, true);

        Assert.That(DungeonCombatCoordinator.ScatterCorpseResources(hit, 3, body, new Random(42)), Is.EqualTo(1));
        Assert.That(body.ResourceChunks.Single(), Is.SameAs(resource));
        Assert.That(resource.IsActive, Is.True);
        Assert.That(resource.Z, Is.EqualTo(3));
        Assert.That(Math.Sqrt(Math.Pow(resource.X - 10, 2) + Math.Pow(resource.Y - 20, 2)),
            Is.InRange(0.299, 1.501));
        Assert.That(DungeonCombatCoordinator.ScatterCorpseResources(hit, 3, body, new Random(42)), Is.Zero);
        Assert.That(body.ResourceChunks.Count, Is.EqualTo(1));
    }

    [Test]
    public void NonDestroyedCorpseRetainsResources()
    {
        var corpse = new MonsterInstance();
        corpse.AddResourceChunk(new ResourceChunkEntity { Id = EntityId.New() });
        var body = new CelestialBodyState();
        var hit = new MonsterService.AttackCorpseResult(corpse, 1, 0, 0, false);
        Assert.That(DungeonCombatCoordinator.ScatterCorpseResources(hit, 0, body, new Random(42)), Is.Zero);
        Assert.That(corpse.ResourceChunks.Count, Is.EqualTo(1));
        Assert.That(body.ResourceChunks, Is.Empty);
    }
}

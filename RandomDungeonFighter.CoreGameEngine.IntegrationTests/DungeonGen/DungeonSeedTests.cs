using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates DungeonSeed behaviour: when zero uses outer seed, when nonzero
/// overrides the outer seed, and different sphere parameters produce different
/// layouts even with the same DungeonSeed.
/// </summary>
[TestFixture]
public class DungeonSeedTests
{
    [Test]
    public void Generate_DungeonSeedZero_UsesOuterSeed()
    {
        var config1 = DefaultConfig(dungeonSeed: 0);
        var config2 = DefaultConfig(dungeonSeed: 0);

        var result1 = RunGeneration(config: config1, seed: 42);
        var result2 = RunGeneration(config: config2, seed: 42);

        Assert.That(result2.DigState.DugCount, Is.EqualTo(result1.DigState.DugCount),
            "DungeonSeed=0 should use the outer seed, producing identical results for the same seed.");
    }

    [Test]
    public void Generate_DungeonSeedZero_DifferentOuterSeeds_ProducesDifferentResults()
    {
        var config1 = DefaultConfig(dungeonSeed: 0);
        var config2 = DefaultConfig(dungeonSeed: 0);

        var result1 = RunGeneration(config: config1, seed: 100);
        var result2 = RunGeneration(config: config2, seed: 200);

        var positions1 = new HashSet<(long, long, long)>(result1.DigState.DugPositions);
        var positions2 = new HashSet<(long, long, long)>(result2.DigState.DugPositions);

        Assert.That(positions2, Is.Not.EquivalentTo(positions1),
            "DungeonSeed=0 with different outer seeds should produce different layouts.");
    }

    [Test]
    public void Generate_NonzeroDungeonSeed_OverridesOuterSeed()
    {
        // Same DungeonSeed, different outer seeds → identical results
        var config1 = DefaultConfig(dungeonSeed: 555);
        var config2 = DefaultConfig(dungeonSeed: 555);

        var result1 = RunGeneration(config: config1, seed: 100);
        var result2 = RunGeneration(config: config2, seed: 999);

        Assert.That(result2.DigState.DugCount, Is.EqualTo(result1.DigState.DugCount),
            "Nonzero DungeonSeed should override outer seed — same DungeonSeed should produce identical results.");

        Assert.That(result2.Layout.Rooms.Count, Is.EqualTo(result1.Layout.Rooms.Count),
            "Room count should be identical with the same DungeonSeed.");
    }

    [Test]
    public void Generate_DifferentDungeonSeeds_ProducesDifferentResults()
    {
        var config1 = DefaultConfig(dungeonSeed: 111);
        var config2 = DefaultConfig(dungeonSeed: 222);

        var result1 = RunGeneration(config: config1, seed: 42);
        var result2 = RunGeneration(config: config2, seed: 42);

        var positions1 = new HashSet<(long, long, long)>(result1.DigState.DugPositions);
        var positions2 = new HashSet<(long, long, long)>(result2.DigState.DugPositions);

        Assert.That(positions2, Is.Not.EquivalentTo(positions1),
            "Different DungeonSeed values should produce different dungeon layouts.");
    }

    [Test]
    public void Generate_SameDungeonSeed_DifferentSphereRadius_ProducesDifferentLayout()
    {
        var config = DefaultConfig(dungeonSeed: 777);

        var smallSphere = CreateSphere(radius: 5.0);
        var largeSphere = CreateSphere(radius: 12.0);

        var result1 = RunGeneration(sphere: smallSphere, config: config);
        var result2 = RunGeneration(sphere: largeSphere, config: config);

        // Different sphere sizes produce different entrance positions (the surface
        // sampling scales with the sphere radius), so the full dug-tile sets differ.
        var positions1 = new HashSet<(long, long, long)>(result1.DigState.DugPositions);
        var positions2 = new HashSet<(long, long, long)>(result2.DigState.DugPositions);

        Assert.That(positions2, Is.Not.EquivalentTo(positions1),
            "Same DungeonSeed with different sphere radii should produce different dungeon layouts (entrance positions differ).");
    }

    [Test]
    public void Generate_NonzeroDungeonSeed_LayoutFullyDeterministic()
    {
        var config = DefaultConfig(dungeonSeed: 42);

        var result1 = RunGeneration(config: config, seed: 1);
        var result2 = RunGeneration(config: config, seed: 2);

        // Verify multiple aspects of determinism
        Assert.That(result2.Layout.Levels.Count, Is.EqualTo(result1.Layout.Levels.Count),
            "Level count should be deterministic with same DungeonSeed.");
        Assert.That(result2.Layout.Corridors.Count, Is.EqualTo(result1.Layout.Corridors.Count),
            "Corridor count should be deterministic with same DungeonSeed.");
        Assert.That(result2.Layout.Junctions.Count, Is.EqualTo(result1.Layout.Junctions.Count),
            "Junction count should be deterministic with same DungeonSeed.");

        var positions1 = new HashSet<(long, long, long)>(result1.DigState.DugPositions);
        var positions2 = new HashSet<(long, long, long)>(result2.DigState.DugPositions);
        Assert.That(positions2, Is.EquivalentTo(positions1),
            "Dug positions should be fully deterministic with the same DungeonSeed.");
    }
}

using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Verifies that the same seed produces identical dungeon layouts (determinism).
/// </summary>
[TestFixture]
public class SeedReproducibilityTests
{
    [Test]
    public void Generate_SameSeed_ProducesIdenticalDugCount()
    {
        var result1 = RunGeneration(seed: 12345);
        var result2 = RunGeneration(seed: 12345);

        Assert.That(result2.DigState.DugCount, Is.EqualTo(result1.DigState.DugCount),
            "Same seed should produce the same number of dug voxels.");
    }

    [Test]
    public void Generate_SameSeed_ProducesIdenticalRoomCount()
    {
        var result1 = RunGeneration(seed: 12345);
        var result2 = RunGeneration(seed: 12345);

        Assert.That(result2.Layout.Rooms.Count, Is.EqualTo(result1.Layout.Rooms.Count),
            "Same seed should produce the same number of rooms.");
    }

    [Test]
    public void Generate_SameSeed_ProducesIdenticalCorridorCount()
    {
        var result1 = RunGeneration(seed: 12345);
        var result2 = RunGeneration(seed: 12345);

        Assert.That(result2.Layout.Corridors.Count, Is.EqualTo(result1.Layout.Corridors.Count),
            "Same seed should produce the same number of corridors.");
    }

    [Test]
    public void Generate_SameSeed_ProducesIdenticalLevelCount()
    {
        var result1 = RunGeneration(seed: 12345);
        var result2 = RunGeneration(seed: 12345);

        Assert.That(result2.Layout.Levels.Count, Is.EqualTo(result1.Layout.Levels.Count),
            "Same seed should produce the same number of levels.");
    }

    [Test]
    public void Generate_SameSeed_ProducesIdenticalRoomPositions()
    {
        var result1 = RunGeneration(seed: 12345);
        var result2 = RunGeneration(seed: 12345);

        Assert.That(result1.Layout.Rooms.Count, Is.EqualTo(result2.Layout.Rooms.Count));

        for (var i = 0; i < result1.Layout.Rooms.Count; i++)
        {
            var r1 = result1.Layout.Rooms[i];
            var r2 = result2.Layout.Rooms[i];
            Assert.That(r2.CenterAbsX, Is.EqualTo(r1.CenterAbsX), $"Room {i} X mismatch.");
            Assert.That(r2.CenterAbsY, Is.EqualTo(r1.CenterAbsY), $"Room {i} Y mismatch.");
            Assert.That(r2.RadiusTiles, Is.EqualTo(r1.RadiusTiles), $"Room {i} radius mismatch.");
            Assert.That(r2.Shape, Is.EqualTo(r1.Shape), $"Room {i} shape mismatch.");
        }
    }

    [Test]
    public void Generate_SameSeed_ProducesIdenticalDugPositions()
    {
        var result1 = RunGeneration(seed: 12345);
        var result2 = RunGeneration(seed: 12345);

        var positions1 = new HashSet<(long, long, long)>(result1.DigState.DugPositions);
        var positions2 = new HashSet<(long, long, long)>(result2.DigState.DugPositions);

        Assert.That(positions2, Is.EquivalentTo(positions1),
            "Same seed should produce identical dug voxel positions.");
    }

    [Test]
    public void Generate_DifferentSeed_ProducesDifferentLayout()
    {
        var result1 = RunGeneration(seed: 100);
        var result2 = RunGeneration(seed: 999);

        var positions1 = new HashSet<(long, long, long)>(result1.DigState.DugPositions);
        var positions2 = new HashSet<(long, long, long)>(result2.DigState.DugPositions);

        Assert.That(positions2, Is.Not.EquivalentTo(positions1),
            "Different seeds should generally produce different layouts.");
    }

    [Test]
    public void Generate_DungeonSeedOverridesSeed_ProducesConsistentLayout()
    {
        var config1 = DefaultConfig(dungeonSeed: 777);
        var config2 = DefaultConfig(dungeonSeed: 777);

        var result1 = RunGeneration(config: config1, seed: 100);
        var result2 = RunGeneration(config: config2, seed: 200);

        Assert.That(result2.DigState.DugCount, Is.EqualTo(result1.DigState.DugCount),
            "DungeonSeed should override the general seed, producing identical results.");
    }
}

using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Creatures.Monsters;

[TestFixture]
public sealed class OrcNameGeneratorTest
{
    [Test]
    public void GenerateMonsterName_is_unique_within_run()
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        var rng = new Random(42);

        for (var i = 0; i < 50; i++)
        {
            var name = OrcNameGenerator.GenerateMonsterName(rng, used);
            Assert.That(used, Does.Contain(name));
        }

        Assert.That(used, Has.Count.EqualTo(50));
    }

    [Test]
    public void GenerateBossName_has_three_parts_and_is_unique()
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        var name = OrcNameGenerator.GenerateBossName(new Random(7), used);

        Assert.Multiple(() =>
        {
            Assert.That(name.Split(' ', StringSplitOptions.RemoveEmptyEntries), Has.Length.EqualTo(3));
            Assert.That(used, Does.Contain(name));
        });
    }

    [Test]
    public void GenerateMonsterName_same_seed_produces_same_first_pick_when_set_empty()
    {
        var used1 = new HashSet<string>(StringComparer.Ordinal);
        var used2 = new HashSet<string>(StringComparer.Ordinal);
        var n1 = OrcNameGenerator.GenerateMonsterName(new Random(99), used1);
        var n2 = OrcNameGenerator.GenerateMonsterName(new Random(99), used2);
        Assert.That(n1, Is.EqualTo(n2));
    }
}

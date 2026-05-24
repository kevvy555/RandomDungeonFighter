using RandomDungeonFighter.CoreGameEngine.Arena;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Arena;

[TestFixture]
public sealed class CombatLoggerHelpersTest
{
    [Test]
    public void GenerateFileName_includes_seed_and_json_extension()
    {
        var name = CombatLogger.GenerateFileName(seed: 4242);
        Assert.That(name, Does.StartWith("arena_4242_"));
        Assert.That(name, Does.EndWith(".json"));
    }

    [Test]
    public void DefaultOutputDirectory_is_under_local_app_data()
    {
        var dir = CombatLogger.DefaultOutputDirectory;
        Assert.That(dir, Does.Contain("RDF"));
        Assert.That(dir, Does.EndWith("ArenaLogs"));
    }
}

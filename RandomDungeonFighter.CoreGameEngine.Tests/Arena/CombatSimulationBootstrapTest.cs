using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Arena;

[TestFixture]
public sealed class CombatSimulationBootstrapTest
{
    [Test]
    public void Create_wires_melee_stack()
    {
        var defs = StubDefinitions.CreateStore();
        var bootstrap = CombatSimulationBootstrap.Create(defs, seed: 42);

        Assert.That(bootstrap.MeleeCombatService, Is.Not.Null);
        Assert.That(bootstrap.CombatService, Is.Not.Null);
        Assert.That(bootstrap.CreatureFactory, Is.Not.Null);
        Assert.That(bootstrap.MonsterService, Is.Not.Null);
    }
}

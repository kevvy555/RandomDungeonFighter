using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Facade;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Facade;

[TestFixture]
public sealed class ItemSystemFacadeFactoryTest
{
    [Test]
    public void CreateDefault_returns_wired_facade()
    {
        var facade = ItemSystemFacadeFactory.CreateDefault();
        Assert.That(facade, Is.Not.Null);
        Assert.That(facade, Is.InstanceOf<IItemSystemFacade>());
    }

    [Test]
    public void CreateMiningOrchestrator_wires_with_definition_store()
    {
        var defs = StubDefinitions.CreateStore();
        var orchestrator = ItemSystemFacadeFactory.CreateMiningOrchestrator(defs);
        Assert.That(orchestrator, Is.Not.Null);
        Assert.That(orchestrator, Is.InstanceOf<IMiningSwingOrchestrator>());
    }

    [Test]
    public void CreateWeaponImpactPipeline_returns_pipeline()
    {
        var defs = StubDefinitions.CreateStore();
        var pipeline = ItemSystemFacadeFactory.CreateWeaponImpactPipeline(defs);
        Assert.That(pipeline, Is.Not.Null);
    }
}

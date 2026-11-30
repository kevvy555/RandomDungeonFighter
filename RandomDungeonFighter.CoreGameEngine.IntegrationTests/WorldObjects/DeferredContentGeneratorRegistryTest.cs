using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldObjects;

public sealed class DeferredContentGeneratorRegistryTest
{
    private sealed class FixtureGenerator : IDeferredContentGenerator
    {
        public int Calls {get;private set;}
        public void GenerateContents(PlacedObject container)
        {
            Calls++;container.DisplayName="Hydrated fixture";
        }
    }

    [Test]
    public void RepeatedHydrationExecutesRegisteredGeneratorOnlyOnce()
    {
        var registry=new DeferredContentGeneratorRegistry();
        var generator=new FixtureGenerator();registry.Register("fixture",generator);registry.Seal();
        var obj=new PlacedObject{IsDeferredContent=true,DeferredContentTypeKey="fixture"};
        registry.Hydrate(obj,obj.DeferredContentTypeKey!);
        registry.Hydrate(obj,obj.DeferredContentTypeKey!);
        Assert.That(generator.Calls,Is.EqualTo(1));
        Assert.That(obj.IsDeferredContent,Is.False);
        Assert.That(obj.DisplayName,Is.EqualTo("Hydrated fixture"));
    }

    [Test]
    public void MissingGeneratorLeavesDeferredStateIntact()
    {
        var registry=new DeferredContentGeneratorRegistry();registry.Seal();
        var obj=new PlacedObject{IsDeferredContent=true,DeferredContentTypeKey="missing"};
        Assert.Throws<InvalidOperationException>(()=>registry.Hydrate(obj,obj.DeferredContentTypeKey!));
        Assert.That(obj.IsDeferredContent,Is.True);
    }
}

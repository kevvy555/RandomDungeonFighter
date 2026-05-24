using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Services.World;

[TestFixture]
public sealed class PlacedExamineServiceTest
{
    [Test]
    public void Examine_returns_display_and_material_name()
    {
        var defs = StubDefinitions.CreateStore();
        var registry = new DeferredContentGeneratorRegistry();
        var sut = new PlacedExamineService(defs, registry);
        var placed = new PlacedObject
        {
            ObjectId = Guid.NewGuid(),
            DisplayName = "Ore pile",
            Mass = 12.5f,
            MaterialId = new DefinitionId("mat_iron"),
            IsScrap = true
        };

        var detail = sut.Examine(placed);

        Assert.Multiple(() =>
        {
            Assert.That(detail.FullName, Is.EqualTo("Ore pile"));
            Assert.That(detail.Weight, Is.EqualTo(12.5).Within(1e-5));
            Assert.That(detail.IsScrap, Is.True);
            Assert.That(detail.MaterialName, Is.Not.Empty);
        });
    }

    [Test]
    public void HydrateDeferred_when_not_deferred_is_no_op()
    {
        var defs = StubDefinitions.CreateStore();
        var registry = new DeferredContentGeneratorRegistry();
        var sut = new PlacedExamineService(defs, registry);
        var placed = new PlacedObject
        {
            ObjectId = Guid.NewGuid(),
            IsDeferredContent = false
        };

        Assert.DoesNotThrow(() => sut.HydrateDeferred(placed, "DungeonChest"));
        Assert.That(placed.IsDeferredContent, Is.False);
    }
}

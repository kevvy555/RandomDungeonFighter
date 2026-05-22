using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Crafting;

[TestFixture]
public sealed class PartFabricationServiceTest
{
    [Test]
    public void Craft_valid_handle_request_returns_part()
    {
        var defs = StubDefinitions.CreateStore();
        var validation = new ValidationService();
        var service = new PartFabricationService(validation);
        var request = new CraftPartRequest(
            CrafterId: EntityId.New(),
            PartDefId: new DefinitionId("struct_handle"),
            PrimaryMaterialId: new DefinitionId("mat_iron"),
            MaterialMQ: 60,
            AdditionalChunkIds: Array.Empty<EntityId>(),
            StationItemId: null,
            OptionalMagicInfusionAmount: 0,
            BuildParameters: new PartBuildParameters(new Transform2D(0, 0, 0, 1, 1), Array.Empty<AnchorDefOverride>()));

        var result = service.Craft(request, defs);

        Assert.Multiple(() =>
        {
            Assert.That(result.Part.DefinitionId.Value, Is.EqualTo("struct_handle"));
            Assert.That(result.Part.MaterialId.Value, Is.EqualTo("mat_iron"));
            Assert.That(result.Events, Is.Not.Empty);
        });
    }

    [Test]
    public void Craft_unknown_part_throws()
    {
        var defs = StubDefinitions.CreateStore();
        var service = new PartFabricationService(new ValidationService());
        var request = new CraftPartRequest(
            EntityId.New(),
            new DefinitionId("part_does_not_exist"),
            new DefinitionId("mat_iron"),
            50,
            Array.Empty<EntityId>(),
            null,
            0,
            new PartBuildParameters(new Transform2D(0, 0, 0, 1, 1), Array.Empty<AnchorDefOverride>()));

        Assert.Throws<InvalidOperationException>(() => service.Craft(request, defs));
    }
}

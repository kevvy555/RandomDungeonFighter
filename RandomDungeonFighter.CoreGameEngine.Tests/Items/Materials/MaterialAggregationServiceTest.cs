using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;
using RandomDungeonFighter.CoreGameEngine.World.Entities;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Materials;

[TestFixture]
public sealed class MaterialAggregationServiceTest
{
    [Test]
    public void AggregateForPart_without_chunks_returns_primary_material()
    {
        var defs = StubDefinitions.CreateStore();
        var part = MakePart(new DefinitionId("mat_iron"), mq: 50, aq: 0, durability01: 1.0);
        var service = new MaterialAggregationService();

        var result = service.AggregateForPart(part, additionalChunks: null, defs);

        Assert.Multiple(() =>
        {
            Assert.That(result.PrimaryMaterialId.Value, Is.EqualTo("mat_iron"));
            Assert.That(result.Effective.StructuralStrength, Is.GreaterThan(0));
            Assert.That(result.Effective.MagicalAffinity, Is.EqualTo(defs.GetMaterial(new DefinitionId("mat_iron")).BaseProps.MagicalAffinity));
        });
    }

    [Test]
    public void AggregateForPart_high_mq_increases_structural_strength()
    {
        var defs = StubDefinitions.CreateStore();
        var service = new MaterialAggregationService();
        var lowMq = service.AggregateForPart(MakePart(new DefinitionId("mat_iron"), mq: 1, aq: 0, durability01: 1.0), null, defs);
        var highMq = service.AggregateForPart(MakePart(new DefinitionId("mat_iron"), mq: 100, aq: 0, durability01: 1.0), null, defs);

        Assert.That(highMq.Effective.StructuralStrength, Is.GreaterThan(lowMq.Effective.StructuralStrength));
    }

    [Test]
    public void AggregateForPart_low_durability_reduces_physical_props_not_magic()
    {
        var defs = StubDefinitions.CreateStore();
        var service = new MaterialAggregationService();
        var pristine = service.AggregateForPart(MakePart(new DefinitionId("mat_iron"), mq: 50, aq: 0, durability01: 1.0), null, defs);
        var worn = service.AggregateForPart(MakePart(new DefinitionId("mat_iron"), mq: 50, aq: 0, durability01: 0.1), null, defs);

        Assert.Multiple(() =>
        {
            Assert.That(worn.Effective.StructuralStrength, Is.LessThan(pristine.Effective.StructuralStrength));
            Assert.That(worn.Effective.MagicalAffinity, Is.EqualTo(pristine.Effective.MagicalAffinity));
        });
    }

    [Test]
    public void AggregateForChunkProcessing_blends_input_chunks_into_output()
    {
        var defs = StubDefinitions.CreateStore();
        var service = new MaterialAggregationService();
        var inputs = new List<ResourceChunkEntity>
        {
            new(new DefinitionId("mat_iron_ore"), 0.2, 0.2, 0.2, 0.5, 0.9, _ => 5000),
            new(new DefinitionId("mat_gold_ore"), 0.1, 0.1, 0.1, 0.5, 0.9, _ => 19300)
        };

        var ironOnly = service.AggregateForChunkProcessing(
            new List<ResourceChunkEntity> { inputs[0] },
            new DefinitionId("mat_iron"),
            defs);
        var blended = service.AggregateForChunkProcessing(inputs, new DefinitionId("mat_iron"), defs);

        Assert.That(blended.Effective.Density, Is.Not.EqualTo(ironOnly.Effective.Density));
    }

    private static ItemPartComponent MakePart(DefinitionId materialId, int mq, int aq, double durability01) =>
        new(
            componentId: EntityId.New(),
            definitionId: new DefinitionId("struct_haft_small"),
            materialId: materialId,
            mq: mq,
            aq: aq,
            transform: Transform3D.Identity,
            durability: new DurabilityState(durability01),
            instability: new InstabilityState(0),
            width: 0.5,
            height: 0.1,
            depth: 0.05);
}

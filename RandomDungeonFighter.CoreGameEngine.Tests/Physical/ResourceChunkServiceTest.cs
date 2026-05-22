using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.World.Entities;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Physical;

[TestFixture]
public sealed class ResourceChunkServiceTest
{
    private static ResourceChunkEntity MakeChunk(
        string materialId, double side, double purity = 0.7, double yield = 0.9, double density = 7800.0) =>
        new(
            new DefinitionId(materialId), side, side, side,
            purity, yield, densityResolver: _ => density);

    [Test]
    public void CanMerge_requires_same_material_and_purity_within_tolerance()
    {
        var a = MakeChunk("mat_iron", 0.1, purity: 0.70);
        var b = MakeChunk("mat_iron", 0.1, purity: 0.75);
        var c = MakeChunk("mat_gold", 0.1, purity: 0.70);

        Assert.Multiple(() =>
        {
            Assert.That(ResourceChunkService.CanMerge(a, b), Is.True);
            Assert.That(ResourceChunkService.CanMerge(a, c), Is.False);
        });
    }

    [Test]
    public void Merge_combines_mass_and_recalculates_cubic_dimensions()
    {
        var target = MakeChunk("mat_iron", 0.1, purity: 0.6);
        var source = MakeChunk("mat_iron", 0.1, purity: 0.8);
        var targetMassBefore = target.Mass;

        ResourceChunkService.Merge(target, source);

        Assert.Multiple(() =>
        {
            Assert.That(target.Mass, Is.GreaterThan(targetMassBefore));
            Assert.That(target.Width, Is.EqualTo(target.Height).Within(1e-6));
            Assert.That(target.Width, Is.EqualTo(target.Depth).Within(1e-6));
            Assert.That(target.Purity, Is.EqualTo(0.7).Within(0.05));
        });
    }

    [Test]
    public void ConsumeMass_fully_depletes_chunk_when_requested_mass_exceeds_available()
    {
        var chunk = MakeChunk("mat_iron", 0.2, purity: 1.0);
        var massBefore = chunk.Mass;
        var consumed = ResourceChunkService.ConsumeMass(chunk, massBefore + 1.0);

        Assert.Multiple(() =>
        {
            Assert.That(consumed, Is.EqualTo(massBefore).Within(1e-6));
            Assert.That(chunk.IsActive, Is.False);
            Assert.That(chunk.Width, Is.EqualTo(0f));
        });
    }

    [Test]
    public void CreateFromMass_produces_cubic_chunk_matching_density()
    {
        const double mass = 2.0;
        const double density = 4000.0;
        var chunk = ResourceChunkService.CreateFromMass(
            new DefinitionId("mat_iron_ore"), mass, density, purity: 0.5, yield: 0.9);

        Assert.Multiple(() =>
        {
            Assert.That(chunk.Mass, Is.EqualTo(mass).Within(1e-3));
            Assert.That(chunk.Width, Is.EqualTo(chunk.Height).Within(1e-6));
            Assert.That(chunk.Purity, Is.EqualTo(0.5));
        });
    }
}

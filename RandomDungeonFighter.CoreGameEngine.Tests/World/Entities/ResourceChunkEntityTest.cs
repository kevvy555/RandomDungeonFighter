using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Interfaces;
using RandomDungeonFighter.CoreGameEngine.World.Entities;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Entities;

[TestFixture]
public sealed class ResourceChunkEntityTest
{
    [Test]
    public void ApplyDamage_reduces_health_and_deactivates_at_zero()
    {
        var chunk = new ResourceChunkEntity(
            new DefinitionId("mat_iron"),
            width: 0.05,
            height: 0.05,
            depth: 0.05,
            purity: 0.9,
            yield: 0.8,
            densityResolver: _ => 7800);

        chunk.Health = 10;
        chunk.MaxHealth = 10;

        var dealt = chunk.ApplyDamage(10);

        Assert.Multiple(() =>
        {
            Assert.That(dealt, Is.EqualTo(10).Within(1e-6));
            Assert.That(chunk.Health, Is.EqualTo(0));
            Assert.That(chunk.IsActive, Is.False);
            Assert.That(chunk.IsTargetable, Is.False);
        });
    }

    [Test]
    public void Constructor_sets_material_and_mass_dimensions()
    {
        var chunk = new ResourceChunkEntity(
            new DefinitionId("mat_copper"),
            0.1, 0.2, 0.3,
            purity: 1,
            yield: 0.5);

        Assert.Multiple(() =>
        {
            Assert.That(chunk.MaterialId.Value, Is.EqualTo("mat_copper"));
            Assert.That(chunk.Purity, Is.EqualTo(1));
            Assert.That(chunk.Yield, Is.EqualTo(0.5));
            Assert.That(chunk.Width, Is.EqualTo(0.1f).Within(1e-5f));
        });
    }

    [Test]
    public void Holdable_and_damageable_ids_match_entity_id()
    {
        var chunk = new ResourceChunkEntity { Id = EntityId.New(), Name = "Ore" };
        Assert.That(((IDamageable)chunk).DamageableId, Is.EqualTo(chunk.Id));
        Assert.That(((IHoldable)chunk).ObjectId, Is.EqualTo(chunk.Id));
    }
}

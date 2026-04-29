using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Body;

[TestFixture]
public sealed class BodyPartDensityResolverFactoryTest
{
    [Test]
    public void Create_WithNullStore_UnknownMaterial_ReturnsFallbackDensity()
    {
        var resolver = BodyPartDensityResolverFactory.Create(null);
        var density = resolver(new DefinitionId("mat_unknown_xyz"));
        Assert.That(density, Is.EqualTo(BodyPartDensityResolverFactory.FallbackDensityKgPerM3));
    }

    [Test]
    public void AttachDensityResolver_AfterPartWithoutResolver_MassEqualsDensityTimesVolume()
    {
        var part = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("Hand"),
            BodyPartType.Hand,
            width: 0.1,
            height: 0.1,
            depth: 0.1);

        part.MaterialId = new DefinitionId("mat_flesh");
        part.AttachDensityResolver(BodyPartDensityResolverFactory.Create(null));

        var expectedVolume = 0.1 * 0.1 * 0.1;
        Assert.That(part.Mass, Is.EqualTo(BodyPartDensityResolverFactory.FallbackDensityKgPerM3 * expectedVolume).Within(1e-9));
    }
}

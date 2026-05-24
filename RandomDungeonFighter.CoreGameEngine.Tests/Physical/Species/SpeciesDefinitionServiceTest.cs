using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Physical.Species;

[TestFixture]
public sealed class SpeciesDefinitionServiceTest
{
    [Test]
    public void Constructor_seeds_from_store()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        var sut = new SpeciesDefinitionService(store);

        Assert.That(sut.Exists(InitialSpeciesData.Human.Definition.SpeciesId), Is.True);
        Assert.That(sut.GetAll(), Is.Not.Empty);
    }

    [Test]
    public void Register_adds_definition_and_exists_returns_true()
    {
        var store = new SpeciesDefinitionStore();
        var sut = new SpeciesDefinitionService(store);
        var def = InitialSpeciesData.Human.Definition;

        sut.Register(def);

        Assert.That(sut.GetDefinition(def.SpeciesId), Is.Not.Null);
        Assert.That(sut.Exists(def.SpeciesId), Is.True);
    }

    [Test]
    public void GetDefinition_unknown_species_returns_null()
    {
        var store = new SpeciesDefinitionStore();
        var sut = new SpeciesDefinitionService(store);

        Assert.That(sut.GetDefinition("unknown_species"), Is.Null);
    }
}

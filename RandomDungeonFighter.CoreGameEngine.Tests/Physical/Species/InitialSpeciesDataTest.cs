using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Physical.Species;

[TestFixture]
public class InitialSpeciesDataTest
{
    [Test]
    public void OrcSpawnProfile_UsesCreaturesContentPaths()
    {
        Assert.Multiple(() =>
        {
            Assert.That(InitialSpeciesData.Orc.SpawnProfile.SpritePrefix,
                Is.EqualTo("Images/Creatures/Orc/Limbs/Orc"));
            Assert.That(InitialSpeciesData.Orc.SpawnProfile.DeadSpritePath,
                Is.EqualTo("Images/Creatures/Orc/Limbs/DeadOrc"));
        });
    }

    [Test]
    public void OrcBossSpawnProfile_UsesSameCompositePathsAsOrc()
    {
        Assert.Multiple(() =>
        {
            Assert.That(InitialSpeciesData.OrcBoss.SpawnProfile.SpritePrefix,
                Is.EqualTo("Images/Creatures/Orc/Limbs/Orc"));
            Assert.That(InitialSpeciesData.OrcBoss.SpawnProfile.DeadSpritePath,
                Is.EqualTo("Images/Creatures/Orc/Limbs/DeadOrc"));
        });
    }

    [Test]
    public void SeedAll_registers_all_playable_and_monster_species()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);

        Assert.That(store.HasSpecies("human"), Is.True);
        Assert.That(store.HasSpecies("orc"), Is.True);
        Assert.That(store.HasSpecies("orc_boss"), Is.True);
        Assert.That(store.HasSpecies("orc_spider"), Is.True);
        Assert.That(store.GetCombatProfile("dwarf").SpeciesId, Is.EqualTo("dwarf"));
        Assert.That(store.GetSpawnProfile("elf").SpeciesId, Is.EqualTo("elf"));
    }

    [Test]
    public void OrcSpiderSpawnProfile_UsesOrcSpiderCreatureFolder()
    {
        Assert.Multiple(() =>
        {
            Assert.That(InitialSpeciesData.OrcSpider.SpawnProfile.SpritePrefix,
                Is.EqualTo("Images/Creatures/Orc_Spider/Limbs/Orc"));
            Assert.That(InitialSpeciesData.OrcSpider.SpawnProfile.DeadSpritePath,
                Is.EqualTo("Images/Creatures/Orc_Spider/Limbs/DeadOrc"));
        });
    }
}

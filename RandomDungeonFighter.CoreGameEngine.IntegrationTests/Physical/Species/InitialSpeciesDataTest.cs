using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Species;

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

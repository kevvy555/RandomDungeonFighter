using System;
using System.Collections.Generic;
using System.IO;
using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Creatures;

[TestFixture]
public sealed class CreatureFactoryTest
{
    private static GameDefinitionStore CreateDefinitions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-creature-factory-defs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, "{\"Version\":1,\"Parts\":[]}");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new GameDefinitionStore(GameDataSeeder.CreateSeedDocument(), partSvc);
    }

    [Test]
    public void CreateMonster_UsesBodyMaterialStructuralStrengthForSurfaceHardness()
    {
        var defs = CreateDefinitions();
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var factory = new CreatureFactory(speciesStore, defs, null, null, proceduralItemSeed: 42);

        var monster = factory.CreateMonster(
            new CreatureBlueprint(
                Kind: CharacterKind.Monster,
                SpeciesId: "orc",
                Strength: 45.0,
                Dexterity: 10.0,
                Intelligence: 10.0,
                WeaponMode: CreatureWeaponEquipmentMode.Procedural,
                ApplyDungeonProceduralKit: false),
            new Random(42),
            new HashSet<string>(StringComparer.Ordinal));

        var expected = defs.GetMaterial(new DefinitionId("mat_flesh")).BaseProps.StructuralStrength;

        Assert.That(monster.BodyMaterialId, Is.EqualTo(new DefinitionId("mat_flesh")));
        Assert.That(monster.SurfaceHardness, Is.EqualTo(expected).Within(1e-9));
        Assert.That(monster.SurfaceHardness, Is.Not.EqualTo(monster.Strength));
    }
}
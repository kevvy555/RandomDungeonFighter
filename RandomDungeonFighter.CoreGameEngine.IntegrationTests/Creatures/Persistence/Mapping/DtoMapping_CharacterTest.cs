using System;
using System.Collections.Generic;
using System.IO;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Creatures.Persistence.Mapping;

[TestFixture]
public sealed class DtoMapping_CharacterTest
{
    private static GameDefinitionStore CreateDefinitions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-character-mapping-defs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, "{\"Version\":1,\"Parts\":[]}");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new GameDefinitionStore(GameDataSeeder.CreateSeedDocument(), partSvc);
    }

    [Test]
    public void ToDomain_UsesBodyMaterialStructuralStrengthForSurfaceHardness()
    {
        var defs = CreateDefinitions();
        var dto = new CharacterDto
        {
            CharacterId = Guid.NewGuid().ToString(),
            Name = "Test",
            SpeciesId = "human",
            Kind = (int)CharacterKind.Player,
            BodyMaterialId = "mat_iron",
            Stats = new Dictionary<string, double>
            {
                ["Strength"] = 32.0,
            },
        };

        var character = dto.ToDomain(defs);
        var expected = defs.GetMaterial(new DefinitionId("mat_iron")).BaseProps.StructuralStrength;

        Assert.That(character.SurfaceHardness, Is.EqualTo(expected).Within(1e-9));
        Assert.That(character.SurfaceHardness, Is.Not.EqualTo(dto.Stats["Strength"]));
    }
}
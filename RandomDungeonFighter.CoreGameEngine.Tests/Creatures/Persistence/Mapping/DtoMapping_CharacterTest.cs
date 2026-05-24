using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Entities;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Creatures.Persistence.Mapping;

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

    [Test]
    public void RoundTrip_ResourceChunk_RestoresMassAfterLoad()
    {
        var defs = CreateDefinitions();
        var copperId = new DefinitionId("mat_copper");
        if (!defs.TryGetMaterial(copperId, out var copperDef))
            Assert.Inconclusive("mat_copper not in seed definitions.");

        var character = new Character
        {
            Id = EntityId.New(),
            Name = "Miner",
            Kind = CharacterKind.Player,
        };
        var chunk = ResourceChunkService.CreateFromMass(
            copperId,
            mass: 22.0,
            density: copperDef.BaseProps.Density,
            purity: 1.0,
            yield: 1.0);
        character.AddResourceChunk(chunk);

        var dto = character.ToDto();
        var loaded = dto.ToDomain(defs);

        Assert.That(loaded.ResourceChunks, Has.Count.EqualTo(1));
        var restored = loaded.ResourceChunks.Values.First();
        Assert.That(restored.Mass, Is.EqualTo(22.0).Within(0.5));
        Assert.That(loaded.GetMaterialSummaries(), Has.Count.EqualTo(1));
        Assert.That(loaded.GetMaterialSummaries()[0].TotalMass, Is.EqualTo(22.0).Within(0.5));
    }

    [Test]
    public void RoundTrip_HeldBodyPart_PreservesInventoryLimb()
    {
        var defs = CreateDefinitions();
        var character = new Character
        {
            Id = EntityId.New(),
            Name = "Fighter",
            Kind = CharacterKind.Player,
        };
        character.AddHeldBodyPart(new HeldBodyPart
        {
            ObjectId = EntityId.New(),
            DisplayName = "Orc Left Hand",
            PartType = BodyPartType.Hand,
            SpeciesId = "orc",
            PrimaryMaterialId = new DefinitionId("mat_flesh"),
            PickupMassKg = 1.5,
            Width = 0.1,
            Height = 0.15,
            Depth = 0.05,
        });

        var loaded = character.ToDto().ToDomain(defs);

        Assert.That(loaded.HeldBodyParts, Has.Count.EqualTo(1));
        Assert.That(loaded.HeldBodyParts[0].DisplayName, Is.EqualTo("Orc Left Hand"));
        Assert.That(loaded.HeldBodyParts[0].PartType, Is.EqualTo(BodyPartType.Hand));
        Assert.That(loaded.HeldBodyParts[0].PickupMassKg, Is.EqualTo(1.5).Within(1e-6));
    }
}
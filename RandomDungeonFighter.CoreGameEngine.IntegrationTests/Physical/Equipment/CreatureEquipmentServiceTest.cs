using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Generation;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Equipment;

[TestFixture]
public sealed class CreatureEquipmentServiceTest
{
    private static StubDefinitionStore CreateStubDefinitions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-equipsvc-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new StubDefinitionStore(partSvc, new StubMaterialDefinitionService());
    }

    [Test]
    public void EquipGeneratedItems_WeaponStrategy_HoldsWeaponInHand()
    {
        var defs = CreateStubDefinitions();
        var storage = new ItemStorageService();
        var equipService = new CreatureEquipmentService(storage, new WeaponEquipStrategy());

        var generator = new ItemGenerator(defs, seed: 12345);
        var parts = WeaponPartCandidates.FromDefinitionStore(defs);
        var materials = WeaponMaterialCandidates.FromDefinitionStore(defs);
        var profile = new WeaponGenerationProfile(
            parts.StructuralWeaponFrames,
            parts.FinishingWeaponStriking,
            materials);

        var monster = CreateMonsterWithHands();
        var weapons = generator.Generate(monster.Id, profile);

        equipService.EquipGeneratedItems(monster, weapons);

        Assert.That(monster.MainHandItemId, Is.Not.Null);
        Assert.That(storage.GetItemsForCharacter(monster.Id).Any(), Is.True);
    }

    [Test]
    public void EquipGeneratedItems_ArmourStrategy_EquipsOnBodyPart()
    {
        var defs = CreateStubDefinitions();
        var storage = new ItemStorageService();
        var lowLevelEquipService = new EquipService();
        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(lowLevelEquipService);
        var armourStrategy = new ArmourEquipStrategy(defs, lowLevelEquipService);
        var equipService = new CreatureEquipmentService(storage, armourStrategy);

        var generator = new ItemGenerator(defs, seed: 777);
        var profile = new ArmourGenerationProfile { SlotChance = 1.0 };

        var speciesDef = CreateTestSpeciesDefinition();
        var monster = CreateMonsterWithBodyParts();
        var armour = generator.Generate(monster.Id, profile);

        equipService.EquipGeneratedItems(monster, armour, speciesDef);

        var storedItems = storage.GetItemsForCharacter(monster.Id).ToList();
        Assert.That(storedItems.Count, Is.GreaterThan(0));
    }

    [Test]
    public void EquipGeneratedItems_NoMatchingStrategy_DoesNotStoreItem()
    {
        var defs = CreateStubDefinitions();
        var storage = new ItemStorageService();
        var equipService = new CreatureEquipmentService(storage, new WeaponEquipStrategy());

        var generator = new ItemGenerator(defs, seed: 777);
        var profile = new ArmourGenerationProfile { SlotChance = 1.0 };
        var monster = CreateMonsterWithBodyParts();
        var armour = generator.Generate(monster.Id, profile);

        equipService.EquipGeneratedItems(monster, armour);

        var storedItems = storage.GetItemsForCharacter(monster.Id).ToList();
        Assert.That(storedItems, Is.Empty);
    }

    [Test]
    public void EquipGeneratedItems_FailedEquip_RemovesFromStorage()
    {
        var defs = CreateStubDefinitions();
        var storage = new ItemStorageService();
        var lowLevelEquipService = new EquipService();
        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(lowLevelEquipService);
        var armourStrategy = new ArmourEquipStrategy(defs, lowLevelEquipService);
        var equipService = new CreatureEquipmentService(storage, armourStrategy);

        var generator = new ItemGenerator(defs, seed: 777);
        var profile = new ArmourGenerationProfile { SlotChance = 1.0 };

        // No body parts or species wear caps -> equip will fail
        var monster = new MonsterInstance { Id = EntityId.New() };
        var armour = generator.Generate(monster.Id, profile);

        equipService.EquipGeneratedItems(monster, armour);

        var storedItems = storage.GetItemsForCharacter(monster.Id).ToList();
        Assert.That(storedItems, Is.Empty);
    }

    [Test]
    public void EquipGeneratedItems_ContainerStrategy_AddsOwnedContainer()
    {
        var defs = CreateStubDefinitions();
        var storage = new ItemStorageService();
        var wearEquip = new EquipService();
        var equipService = new CreatureEquipmentService(storage, new ContainerEquipStrategy(defs, wearEquip));
        var generator = new ItemGenerator(defs, seed: 1234);
        var profile = new ContainerGenerationProfile(
            ContainerPartCandidates.FromDefinitionStore(defs),
            ContainerMaterialCandidates.FromDefinitionStore(defs))
        {
            GenerationChance = 1.0
        };

        var monster = CreateMonsterWithHands();
        var containers = generator.Generate(monster.Id, profile);
        equipService.EquipGeneratedItems(monster, containers);

        Assert.That(containers, Is.Not.Empty);
        var containerId = containers[0].Item.ItemId;
        Assert.That(monster.OwnsItem(containerId), Is.True);

        var stored = storage.GetItemsForCharacter(monster.Id).FirstOrDefault(i => i.ItemId == containerId);
        Assert.That(stored, Is.Not.Null);
        Assert.That(stored!.Parts[stored.RootPartId].Compartment, Is.Not.Null);
    }

    private static BodyPartComponent MakePart(BodyPartType type, double width = 0.1, double height = 0.1, double depth = 0.1)
    {
        return new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            type,
            width, height, depth);
    }

    private static MonsterInstance CreateMonsterWithHands()
    {
        var monster = new MonsterInstance { Id = EntityId.New() };
        monster.SetBodyParts(new[] { MakePart(BodyPartType.Hand), MakePart(BodyPartType.Hand) });
        return monster;
    }

    private static MonsterInstance CreateMonsterWithBodyParts()
    {
        var monster = new MonsterInstance { Id = EntityId.New() };
        monster.SetBodyParts(new[]
        {
            MakePart(BodyPartType.Torso, 0.3, 0.5, 0.2),
            MakePart(BodyPartType.Head, 0.2, 0.2, 0.2),
            MakePart(BodyPartType.Hand),
            MakePart(BodyPartType.Hand),
            MakePart(BodyPartType.UpperArm, 0.1, 0.3, 0.1),
            MakePart(BodyPartType.LowerArm, 0.08, 0.25, 0.08),
            MakePart(BodyPartType.UpperLeg, 0.15, 0.4, 0.15),
            MakePart(BodyPartType.LowerLeg, 0.1, 0.35, 0.1),
            MakePart(BodyPartType.Foot, 0.1, 0.05, 0.25),
        });
        return monster;
    }

    private static SpeciesDefinition CreateTestSpeciesDefinition()
    {
        var wearCaps = new Dictionary<BodyPartType, BodyPartWearCapability>
        {
            [BodyPartType.Torso] = new() { CanWear = true, MaxWearSlots = 3 },
            [BodyPartType.Head] = new() { CanWear = true, MaxWearSlots = 2 },
            [BodyPartType.UpperArm] = new() { CanWear = true, MaxWearSlots = 2 },
            [BodyPartType.LowerArm] = new() { CanWear = true, MaxWearSlots = 2 },
            [BodyPartType.Hand] = new() { CanWear = true, MaxWearSlots = 2 },
            [BodyPartType.UpperLeg] = new() { CanWear = true, MaxWearSlots = 2 },
            [BodyPartType.LowerLeg] = new() { CanWear = true, MaxWearSlots = 2 },
            [BodyPartType.Foot] = new() { CanWear = true, MaxWearSlots = 2 },
        };

        return new SpeciesDefinition(
            SpeciesId: "test_species",
            DisplayName: "Test Species",
            BodyPartSlots: System.Array.Empty<BodyPartSlotTemplate>(),
            DefaultBodyMaterialId: new DefinitionId("mat_flesh"),
            MinTotalHeight: 1.7,
            MaxTotalHeight: 1.9)
        {
            WearCapabilities = wearCaps,
        };
    }
}

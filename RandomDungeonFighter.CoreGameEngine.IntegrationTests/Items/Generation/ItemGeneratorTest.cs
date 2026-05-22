using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Generation;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Generation;

[TestFixture]
public sealed class ItemGeneratorTest
{
    private static StubDefinitionStore CreateStubDefinitions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-itemgen-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new StubDefinitionStore(partSvc, new StubMaterialDefinitionService());
    }

    [Test]
    public void Generate_WithWeaponProfile_EmptyMaterials_ReturnsEmpty()
    {
        var defs = CreateStubDefinitions();
        var generator = new ItemGenerator(defs, seed: 42);
        var parts = WeaponPartCandidates.FromDefinitionStore(defs);
        var profile = new WeaponGenerationProfile(
            parts.StructuralWeaponFrames,
            parts.FinishingWeaponStriking,
            Array.Empty<DefinitionId>());

        var items = generator.Generate(EntityId.New(), profile);

        Assert.That(items, Is.Empty);
    }

    [Test]
    public void Generate_WithWeaponProfile_ValidCandidates_ProducesWeapon()
    {
        var defs = CreateStubDefinitions();
        var generator = new ItemGenerator(defs, seed: 12345);
        var parts = WeaponPartCandidates.FromDefinitionStore(defs);
        var materials = WeaponMaterialCandidates.FromDefinitionStore(defs);
        var profile = new WeaponGenerationProfile(
            parts.StructuralWeaponFrames,
            parts.FinishingWeaponStriking,
            materials);

        var ownerId = EntityId.New();
        var items = generator.Generate(ownerId, profile);

        Assert.That(items, Is.Not.Empty);
        var weapon = items[0].Item;
        Assert.That(weapon.OwnerCharacterId, Is.EqualTo(ownerId));
        Assert.That(weapon.LifecycleState, Is.EqualTo(ItemLifecycleState.Finalized));
        Assert.That(weapon.Parts.Count, Is.GreaterThanOrEqualTo(2));
        var rootMat = weapon.Parts[weapon.RootPartId].MaterialId;
        Assert.That(materials.Any(c => c == rootMat), Is.True);
    }

    [Test]
    public void Generate_WithWeaponProfile_RequestIsWeaponAssemblyMode()
    {
        var defs = CreateStubDefinitions();
        var generator = new ItemGenerator(defs, seed: 99);
        var parts = WeaponPartCandidates.FromDefinitionStore(defs);
        var materials = WeaponMaterialCandidates.FromDefinitionStore(defs);
        var profile = new WeaponGenerationProfile(
            parts.StructuralWeaponFrames,
            parts.FinishingWeaponStriking,
            materials);

        var items = generator.Generate(EntityId.New(), profile);

        if (items.Count > 0)
        {
            var mode = items[0].Request.AssemblyMode;
            Assert.That(mode, Is.EqualTo(ItemAssemblyMode.WeaponSingleHead)
                .Or.EqualTo(ItemAssemblyMode.WeaponDualHead));
        }
    }

    [Test]
    public void Generate_WithArmourProfile_ProducesWearableItems()
    {
        var defs = CreateStubDefinitions();
        var generator = new ItemGenerator(defs, seed: 777);
        var profile = new ArmourGenerationProfile { SlotChance = 1.0 };

        var items = generator.Generate(EntityId.New(), profile);

        Assert.That(items.Count, Is.GreaterThan(0));
        foreach (var generated in items)
        {
            Assert.That(generated.Item.IsWearable, Is.True);
            Assert.That(generated.Request.AssemblyMode, Is.EqualTo(ItemAssemblyMode.SinglePart));
            Assert.That(generated.Request.TargetBodyPartType, Is.Not.Null);
            Assert.That(generated.Item.Parts.Count, Is.EqualTo(1));
        }
    }

    [Test]
    public void Generate_WithArmourProfile_ZeroChance_ReturnsEmpty()
    {
        var defs = CreateStubDefinitions();
        var generator = new ItemGenerator(defs, seed: 42);
        var profile = new ArmourGenerationProfile { SlotChance = 0.0 };

        var items = generator.Generate(EntityId.New(), profile);

        Assert.That(items, Is.Empty);
    }

    [Test]
    public void Generate_SetsOwnerOnAllItems()
    {
        var defs = CreateStubDefinitions();
        var generator = new ItemGenerator(defs, seed: 555);
        var profile = new ArmourGenerationProfile { SlotChance = 1.0 };
        var ownerId = EntityId.New();

        var items = generator.Generate(ownerId, profile);

        foreach (var generated in items)
        {
            Assert.That(generated.Item.OwnerCharacterId, Is.EqualTo(ownerId));
        }
    }

    [Test]
    public void WeaponPartCandidates_IncludeExpandedWeaponFramesAndHeads()
    {
        var defs = CreateStubDefinitions();
        var parts = WeaponPartCandidates.FromDefinitionStore(defs);

        Assert.That(parts.StructuralWeaponFrames, Does.Contain(new DefinitionId("struct_grip_dagger")));
        Assert.That(parts.StructuralWeaponFrames, Does.Contain(new DefinitionId("struct_haft_great")));
        Assert.That(parts.StructuralWeaponFrames, Does.Contain(new DefinitionId("struct_staff")));
        Assert.That(parts.FinishingWeaponStriking, Does.Contain(new DefinitionId("finish_blade_great")));
        Assert.That(parts.FinishingWeaponStriking, Does.Contain(new DefinitionId("finish_flail_head")));
        Assert.That(parts.FinishingWeaponStriking, Does.Contain(new DefinitionId("finish_pick_head_medium")));
    }

    [Test]
    public void Generate_WithExpandedWeaponPool_ProducesMultipleWeaponFamilies()
    {
        var defs = CreateStubDefinitions();
        var parts = WeaponPartCandidates.FromDefinitionStore(defs);
        var materials = WeaponMaterialCandidates.FromDefinitionStore(defs);
        var profile = new WeaponGenerationProfile(
            parts.StructuralWeaponFrames,
            parts.FinishingWeaponStriking,
            materials);

        var rootIds = new HashSet<string>(StringComparer.Ordinal);
        var finishIds = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < 60; i++)
        {
            var generator = new ItemGenerator(defs, seed: 1000 + i);
            var generated = generator.Generate(EntityId.New(), profile);
            if (generated.Count == 0)
                continue;

            var request = generated[0].Request;
            rootIds.Add(request.RootPartDefinitionId.Value);
            if (request.FinishingPartId1 is not null)
                finishIds.Add(request.FinishingPartId1.Value.Value);
        }

        Assert.That(rootIds.Count, Is.GreaterThanOrEqualTo(4));
        Assert.That(finishIds.Count, Is.GreaterThanOrEqualTo(6));
    }

    [Test]
    public void Generate_WithContainerProfile_BuildsItemWithCompartment()
    {
        var defs = CreateStubDefinitions();
        var generator = new ItemGenerator(defs, seed: 333);
        var profile = new ContainerGenerationProfile(
            ContainerPartCandidates.FromDefinitionStore(defs),
            ContainerMaterialCandidates.FromDefinitionStore(defs))
        {
            GenerationChance = 1.0
        };

        var generated = generator.Generate(EntityId.New(), profile);

        Assert.That(generated, Is.Not.Empty);
        var item = generated[0].Item;
        var request = generated[0].Request;
        Assert.That(request.AssemblyMode, Is.EqualTo(ItemAssemblyMode.SinglePart));
        Assert.That(request.TargetBodyPartType, Is.Null);
        Assert.That(request.IsWearable, Is.False);

        var rootPart = item.Parts[item.RootPartId];
        Assert.That(rootPart.Compartment, Is.Not.Null);
        Assert.That(rootPart.Compartment!.MaxVolume, Is.GreaterThan(0.0));
        Assert.That(rootPart.Compartment.MaxWeight, Is.GreaterThan(0.0));
    }
}

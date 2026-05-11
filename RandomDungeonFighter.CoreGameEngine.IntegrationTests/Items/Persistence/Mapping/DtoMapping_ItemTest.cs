using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Persistence.Mapping;

[TestFixture]
public sealed class DtoMapping_ItemTest
{
    private static readonly JsonSerializerOptions WebJsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    [Test]
    public void ToDto_ToDomain_PreservesPartPhysicalStateCompartmentArmourAndItemFlags()
    {
        var itemId = new EntityId(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
        var rootId = new EntityId(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));
        var childId = new EntityId(Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"));
        var bodyPartId = new EntityId(Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"));
        var contentA = new EntityId(Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"));
        var contentB = new EntityId(Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"));

        var rootPart = new ItemPartComponent(
            rootId,
            new DefinitionId("part_root"),
            new DefinitionId("mat_steel"),
            mq: 70,
            aq: 80,
            new Transform3D(1, 2, 3, 45, 1.1, 1.2, 1.3),
            new DurabilityState(0.42),
            new InstabilityState(7),
            width: 0.05,
            height: 0.06,
            depth: 0.07)
        {
            Compartment = new Compartment
            {
                SourcePartId = rootId,
                MaxVolume = 10,
                MaxWeight = 5,
                CurrentVolume = 2,
                CurrentWeight = 1.5,
                AccessSpeed = 0.9f,
                IsDetachable = true,
            },
        };
        rootPart.Compartment!.Contents.Add(contentA);
        rootPart.Compartment.Contents.Add(contentB);

        var childPart = new ItemPartComponent(
            childId,
            new DefinitionId("part_child"),
            new DefinitionId("mat_leather"),
            mq: 50,
            aq: 60,
            Transform3D.Identity,
            new DurabilityState(0.88),
            new InstabilityState(2),
            width: 0.2,
            height: 0.3,
            depth: 0.4);

        var item = new ItemInstance(new SchemaVersion(3), new DefinitionVersion("2.1"), itemId, rootId)
        {
            LifecycleState = ItemLifecycleState.Finalized,
            IsScrap = true,
            IsPlaceable = true,
            IsWearable = true,
            EquipMode = EquipMode.Inseparable,
            OwnerCharacterId = new EntityId(Guid.Parse("99999999-9999-9999-9999-999999999999")),
        };
        item.Tags.Add("tagB");
        item.Tags.Add("tagA");
        item.Parts[rootId] = rootPart;
        item.Parts[childId] = childPart;
        item.Connections.Add(new ConnectionInstance(rootId, childId, AnchorKind.Augment, "slot-a"));
        item.ArmourCoverage =
        [
            new ArmourPartCoverage
            {
                ItemPartId = rootId,
                BodyPartId = bodyPartId,
                CoveragePercent = 0.75f,
                ThicknessAtPart = 2.5f,
                ArmourVolumeAtPart = 0.001,
                ArmourMassAtPart = 0.5,
                MaterialStructuralStrength = 100,
                MaterialDurability = 200,
                MaterialDensity = 7800,
                ProtectionRating = 10,
                WearResistance = 0.8,
                Durability = 55f,
                MaxDurability = 100f,
            },
        ];

        var dto = item.ToDto();
        var restored = dto.ToDomain();

        Assert.That(restored.SchemaVersion.Value, Is.EqualTo(3));
        Assert.That(restored.DefinitionVersion.Value, Is.EqualTo("2.1"));
        Assert.That(restored.ItemId, Is.EqualTo(itemId));
        Assert.That(restored.RootPartId, Is.EqualTo(rootId));
        Assert.That(restored.LifecycleState, Is.EqualTo(ItemLifecycleState.Finalized));
        Assert.That(restored.OwnerCharacterId, Is.EqualTo(item.OwnerCharacterId));
        Assert.That(restored.Tags, Is.EquivalentTo(new[] { "tagA", "tagB" }));
        Assert.That(restored.IsScrap, Is.True);
        Assert.That(restored.IsPlaceable, Is.True);
        Assert.That(restored.IsWearable, Is.True);
        Assert.That(restored.EquipMode, Is.EqualTo(EquipMode.Inseparable));
        Assert.That(restored.Parts.Count, Is.EqualTo(2));
        Assert.That(restored.Connections.Count, Is.EqualTo(1));
        Assert.That(restored.Connections[0], Is.EqualTo(new ConnectionInstance(rootId, childId, AnchorKind.Augment, "slot-a")));

        var rRoot = restored.Parts[rootId];
        Assert.That(rRoot.Durability.Current01, Is.EqualTo(0.42).Within(1e-9));
        Assert.That(rRoot.Instability.Current, Is.EqualTo(7));
        Assert.That(rRoot.Width, Is.EqualTo(0.05));
        Assert.That(rRoot.Height, Is.EqualTo(0.06));
        Assert.That(rRoot.Depth, Is.EqualTo(0.07));
        Assert.That(rRoot.Transform.X, Is.EqualTo(1));
        Assert.That(rRoot.Transform.RotationDeg, Is.EqualTo(45));
        Assert.That(rRoot.Compartment, Is.Not.Null);
        Assert.That(rRoot.Compartment!.MaxVolume, Is.EqualTo(10));
        Assert.That(rRoot.Compartment.CurrentWeight, Is.EqualTo(1.5));
        Assert.That(rRoot.Compartment.Contents, Is.EquivalentTo(new[] { contentA, contentB }));

        var rChild = restored.Parts[childId];
        Assert.That(rChild.Durability.Current01, Is.EqualTo(0.88).Within(1e-9));
        Assert.That(rChild.Instability.Current, Is.EqualTo(2));
        Assert.That(rChild.Width, Is.EqualTo(0.2));

        Assert.That(restored.ArmourCoverage, Is.Not.Null);
        Assert.That(restored.ArmourCoverage!.Count, Is.EqualTo(1));
        var cov = restored.ArmourCoverage[0];
        Assert.That(cov.ItemPartId, Is.EqualTo(rootId));
        Assert.That(cov.BodyPartId, Is.EqualTo(bodyPartId));
        Assert.That(cov.CoveragePercent, Is.EqualTo(0.75f));
        Assert.That(cov.Durability, Is.EqualTo(55f));
        Assert.That(cov.MaxDurability, Is.EqualTo(100f));
    }

    [Test]
    public void ItemDto_JsonRoundTrip_MatchesDalSerializerDefaults()
    {
        var itemId = new EntityId(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var rootId = new EntityId(Guid.Parse("22222222-2222-2222-2222-222222222222"));

        var part = new ItemPartComponent(
            rootId,
            new DefinitionId("p1"),
            new DefinitionId("m1"),
            1,
            2,
            Transform3D.Identity,
            new DurabilityState(0.25),
            new InstabilityState(3),
            0.4,
            0.5,
            0.6);

        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemId, rootId);
        item.Parts[rootId] = part;

        var dto = item.ToDto();
        var json = JsonSerializer.Serialize(dto, WebJsonOptions);
        var roundDto = JsonSerializer.Deserialize<ItemDto>(json, WebJsonOptions);
        Assert.That(roundDto, Is.Not.Null);

        var again = roundDto!.ToDomain();
        Assert.That(again.Parts[rootId].Durability.Current01, Is.EqualTo(0.25).Within(1e-9));
        Assert.That(again.Parts[rootId].Instability.Current, Is.EqualTo(3));
        Assert.That(again.Parts[rootId].Width, Is.EqualTo(0.4));
    }

    [Test]
    public void ToDomain_WithDefinitionStore_RehydratesPartExtentsFromLibrary()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-dto-rehydrate-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        partSvc.SavePart(new PartAuthoringDefinition(
            new DefinitionId("lib_ext_part"),
            "Lib Ext Part",
            PartCategory.Structural,
            DefaultWidth: 0.88,
            DefaultHeight: 0.77,
            DefaultDepth: 0.066,
            Anchors: Array.Empty<AnchorAuthoringDef>(),
            DefaultSprite: null));

        var defs = new GameDefinitionStore(new GameDefinitionsDocument(), partSvc);

        var partId = new EntityId(Guid.Parse("33333333-3333-3333-3333-333333333333"));
        var itemId = new EntityId(Guid.Parse("44444444-4444-4444-4444-444444444444"));
        var dto = new ItemDto
        {
            SchemaVersion = 1,
            DefinitionVersion = "v1.0",
            ItemId = itemId.Value.ToString("D"),
            RootPartId = partId.Value.ToString("D"),
            LifecycleState = ItemLifecycleState.Finalized.ToString(),
            Parts =
            [
                new PartDto
                {
                    PartId = partId.Value.ToString("D"),
                    DefinitionId = "lib_ext_part",
                    MaterialId = "mat_iron",
                    MQ = 1,
                    AQ = 2,
                    Width = 0.01,
                    Height = 0.02,
                    Depth = 0.03,
                    Transform = new TransformDto(),
                },
            ],
            Connections = [],
        };

        var item = dto.ToDomain(defs);
        var p = item.Parts.Values.Single();
        Assert.That(p.Width, Is.EqualTo(0.88).Within(1e-9));
        Assert.That(p.Height, Is.EqualTo(0.77).Within(1e-9));
        Assert.That(p.Depth, Is.EqualTo(0.066).Within(1e-9));
    }
}

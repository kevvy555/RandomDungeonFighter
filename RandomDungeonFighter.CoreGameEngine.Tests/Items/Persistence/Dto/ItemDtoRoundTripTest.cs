using System;
using System.Collections.Generic;
using System.Text.Json;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Persistence.Dto;

[TestFixture]
public sealed class ItemDtoRoundTripTest
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    [Test]
    public void ItemDto_RoundTripsThroughJson()
    {
        var dto = new ItemDto
        {
            SchemaVersion = 2,
            DefinitionVersion = "seed-v1",
            ItemId = Guid.NewGuid().ToString(),
            RootPartId = Guid.NewGuid().ToString(),
            LifecycleState = "Active",
            IsWearable = true,
            Tags = ["weapon", "test"],
            Parts =
            [
                new PartDto
                {
                    PartId = Guid.NewGuid().ToString(),
                    DefinitionId = "part_blade",
                    MaterialId = "mat_iron",
                    MQ = 3,
                    AQ = 2,
                    Width = 0.4,
                    Height = 0.05,
                    Depth = 0.12
                }
            ],
            ArmourCoverage =
            [
                new ArmourPartCoverageDto
                {
                    ItemPartId = Guid.NewGuid().ToString(),
                    BodyPartId = Guid.NewGuid().ToString(),
                    CoveragePercent = 0.85f,
                    ThicknessAtPart = 3.5f,
                    CurrentDurability = 72f,
                    MaxDurability = 100f,
                    MaterialStructuralStrength = 0.7,
                    MaterialDurability = 0.8
                }
            ]
        };

        var json = JsonSerializer.Serialize(dto, JsonOptions);
        var roundTrip = JsonSerializer.Deserialize<ItemDto>(json, JsonOptions);

        Assert.That(roundTrip, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(roundTrip!.SchemaVersion, Is.EqualTo(dto.SchemaVersion));
            Assert.That(roundTrip.DefinitionVersion, Is.EqualTo(dto.DefinitionVersion));
            Assert.That(roundTrip.ItemId, Is.EqualTo(dto.ItemId));
            Assert.That(roundTrip.Parts, Has.Count.EqualTo(1));
            Assert.That(roundTrip.Parts[0].DefinitionId, Is.EqualTo("part_blade"));
            Assert.That(roundTrip.ArmourCoverage, Has.Count.EqualTo(1));
            Assert.That(roundTrip.ArmourCoverage![0].CoveragePercent, Is.EqualTo(0.85f).Within(1e-6));
            Assert.That(roundTrip.Tags, Does.Contain("weapon"));
        });
    }

    [Test]
    public void PartDto_RoundTripsThroughJson()
    {
        var dto = new PartDto
        {
            PartId = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
            DefinitionId = "part_handle",
            MaterialId = "mat_wood",
            MQ = 5,
            AQ = 4,
            Width = 0.2,
            Height = 0.9,
            Depth = 0.15,
            Transform = new TransformDto { X = 1, Y = 2, Z = 3, RotationDeg = 45 },
            Durability = new DurabilityDto { Current01 = 0.42 },
            Instability = new InstabilityDto { Current = 7 }
        };

        var roundTrip = JsonSerializer.Deserialize<PartDto>(
            JsonSerializer.Serialize(dto, JsonOptions), JsonOptions);

        Assert.That(roundTrip, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(roundTrip!.PartId, Is.EqualTo(dto.PartId));
            Assert.That(roundTrip.Width, Is.EqualTo(0.2).Within(1e-9));
            Assert.That(roundTrip.Durability.Current01, Is.EqualTo(0.42).Within(1e-9));
            Assert.That(roundTrip.Instability.Current, Is.EqualTo(7));
        });
    }

    [Test]
    public void ArmourPartCoverageDto_RoundTripsThroughJson()
    {
        var dto = new ArmourPartCoverageDto
        {
            ItemPartId = Guid.NewGuid().ToString(),
            BodyPartId = Guid.NewGuid().ToString(),
            CoveragePercent = 1f,
            ThicknessAtPart = 2.5f,
            ArmourMassAtPart = 4.2,
            ArmourVolumeAtPart = 0.001,
            MaterialDensity = 7800,
            CurrentDurability = 40f,
            MaxDurability = 90f
        };

        var roundTrip = JsonSerializer.Deserialize<ArmourPartCoverageDto>(
            JsonSerializer.Serialize(dto, JsonOptions), JsonOptions);

        Assert.That(roundTrip, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(roundTrip!.ItemPartId, Is.EqualTo(dto.ItemPartId));
            Assert.That(roundTrip.ArmourMassAtPart, Is.EqualTo(4.2).Within(1e-9));
            Assert.That(roundTrip.CurrentDurability, Is.EqualTo(40f));
        });
    }

    [Test]
    public void SessionDto_RoundTripsThroughJson()
    {
        var dto = new SessionDto
        {
            SchemaVersion = 1,
            DefinitionVersion = "defs-2026",
            SessionId = Guid.NewGuid().ToString(),
            Tick = 128_000,
            CharacterIds = ["char-a", "char-b"],
            ItemIds = ["item-1", "item-2", "item-3"]
        };

        var roundTrip = JsonSerializer.Deserialize<SessionDto>(
            JsonSerializer.Serialize(dto, JsonOptions), JsonOptions);

        Assert.That(roundTrip, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(roundTrip!.SessionId, Is.EqualTo(dto.SessionId));
            Assert.That(roundTrip.Tick, Is.EqualTo(128_000));
            Assert.That(roundTrip.CharacterIds, Has.Count.EqualTo(2));
            Assert.That(roundTrip.ItemIds, Has.Count.EqualTo(3));
        });
    }
}

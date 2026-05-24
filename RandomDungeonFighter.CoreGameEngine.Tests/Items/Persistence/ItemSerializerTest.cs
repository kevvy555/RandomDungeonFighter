using System;
using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Persistence;

[TestFixture]
public sealed class ItemSerializerTest
{
    private static ItemInstance CreateItemWithPart()
    {
        var defs = StubDefinitions.CreateStore();
        var partDef = defs.GetAllParts().First();
        var mat = defs.GetAllMaterials().First();
        var itemId = EntityId.New();
        var partId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), itemId, partId);
        item.Parts[partId] = new ItemPartComponent(
            partId, partDef.Id, mat.Id, mq: 50, aq: 60,
            Transform3D.Identity, new DurabilityState(1), new InstabilityState(0),
            width: 0.1, height: 0.2, depth: 0.05, densityResolver: _ => 7800);
        return item;
    }

    [Test]
    public void ToDto_FromDto_round_trips_item()
    {
        var serializer = new ItemSerializer(StubDefinitions.CreateStore());
        var item = CreateItemWithPart();
        var dto = serializer.ToDto(item);
        var restored = serializer.FromDto(dto);
        Assert.That(restored.ItemId, Is.EqualTo(item.ItemId));
        Assert.That(restored.Parts.Count, Is.EqualTo(1));
    }

    [Test]
    public void StatusEffect_round_trip()
    {
        var serializer = new ItemSerializer();
        var src = EntityId.New();
        var tgt = EntityId.New();
        var effect = new StatusEffectInstance(
            new DefinitionId("status_bleed"),
            src, tgt, 2, 12.5);
        var dto = serializer.ToDto(effect);
        var restored = serializer.FromDto(dto);
        Assert.Multiple(() =>
        {
            Assert.That(restored.StatusId.Value, Is.EqualTo("status_bleed"));
            Assert.That(restored.SourceItemId, Is.EqualTo(src));
            Assert.That(restored.TargetId, Is.EqualTo(tgt));
            Assert.That(restored.Stacks, Is.EqualTo(2));
            Assert.That(restored.RemainingSeconds, Is.EqualTo(12.5).Within(1e-6));
        });
    }

    [Test]
    public void CharacterSnapshot_round_trip()
    {
        var serializer = new ItemSerializer();
        var character = new Character
        {
            Id = EntityId.New(),
            Name = "Hero",
            Strength = 55,
            Dexterity = 44,
            Intelligence = 33,
            CraftingSkill = 22,
            LifeforceCurrent = 80,
            LifeforceMax = 100,
            CurrentCarryMass = 5,
            MaxCarryMass = 50,
        };
        var dto = serializer.ToDto(character);
        var stats = serializer.FromDto(dto);
        Assert.Multiple(() =>
        {
            Assert.That(stats.Strength, Is.EqualTo(55));
            Assert.That(stats.Dexterity, Is.EqualTo(44));
            Assert.That(stats.Intelligence, Is.EqualTo(33));
            Assert.That(stats.CraftingSkill, Is.EqualTo(22));
            Assert.That(stats.LifeforceCurrent, Is.EqualTo(80).Within(1e-6));
        });
    }

    [Test]
    public void ToJson_FromJson_round_trips_item_dto()
    {
        var serializer = new ItemSerializer(StubDefinitions.CreateStore());
        var item = CreateItemWithPart();
        var dto = serializer.ToDto(item);
        var json = serializer.ToJson(dto);
        var restoredDto = serializer.FromJson<ItemDto>(json);
        var restored = serializer.FromDto(restoredDto);
        Assert.That(restored.ItemId, Is.EqualTo(item.ItemId));
    }
}

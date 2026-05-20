using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Items;
using System;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;

[TestFixture]
public sealed class ItemAssemblyLayoutTest
{
    [Test]
    public void TryBuildItemLayout_TwoParts_FitsTarget()
    {
        var defs = ItemAssemblyTestFixture.CreateDefinitionStore();
        var rootId = EntityId.New();
        var headId = EntityId.New();
        var item = new ItemInstance(
            ItemAssemblyTestFixture.TestSchema,
            ItemAssemblyTestFixture.TestDefinitionVersion,
            EntityId.New(),
            rootId);

        item.Parts[rootId] = new ItemPartComponent(
            rootId,
            new DefinitionId("struct_handle"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            new Transform3D(0, 0, 0, 0, 1, 1, 1),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.1,
            height: 0.5,
            depth: 0.05);

        item.Parts[headId] = new ItemPartComponent(
            headId,
            new DefinitionId("finish_blade_short"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            new Transform3D(0, 0.3, 0, 0, 1, 1, 1),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.05,
            height: 0.3,
            depth: 0.02);

        item.RootPartId = rootId;

        var ok = ItemAssemblyLayout.TryBuildItemLayout(item, 128, 128, 0.9f, defs, out var entries);
        Assert.That(ok, Is.True);
        Assert.That(entries.Count, Is.EqualTo(2));
        foreach (var e in entries)
        {
            Assert.That(e.WidthPx, Is.InRange(4f, 128f));
            Assert.That(e.HeightPx, Is.InRange(4f, 128f));
            Assert.That(e.ScreenX, Is.InRange(0f, 128f));
            Assert.That(e.ScreenY, Is.InRange(0f, 128f));
        }
    }

    [Test]
    public void TryBuildItemLayout_SkipsNullPartValues()
    {
        var defs = ItemAssemblyTestFixture.CreateDefinitionStore();
        var rootId = EntityId.New();
        var item = new ItemInstance(
            ItemAssemblyTestFixture.TestSchema,
            ItemAssemblyTestFixture.TestDefinitionVersion,
            EntityId.New(),
            rootId);
        item.Parts[rootId] = new ItemPartComponent(
            rootId,
            new DefinitionId("struct_handle"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.1,
            height: 0.5,
            depth: 0.05);
        item.Parts[new EntityId(Guid.NewGuid())] = null!;
        item.RootPartId = rootId;

        var ok = ItemAssemblyLayout.TryBuildItemLayout(item, 128, 128, 1f, defs, out var entries);
        Assert.That(ok, Is.True);
        Assert.That(entries.Count, Is.EqualTo(1));
        Assert.That(entries[0].Part, Is.Not.Null);
    }

    [Test]
    public void TryBuildItemLayout_ZeroInstanceExtents_UsesDefinitionSizesWhenDefsProvided()
    {
        var defs = ItemAssemblyTestFixture.CreateDefinitionStore();
        var item = ItemAssemblyTestFixture.CreateTwoPartSword();

        var ok = ItemAssemblyLayout.TryBuildItemLayout(item, 512, 512, 1f, defs, out var entries);
        Assert.That(ok, Is.True);
        Assert.That(entries.Count, Is.EqualTo(2));
        Assert.That(entries[0].WidthPx, Is.GreaterThan(4f));
        Assert.That(entries[1].HeightPx, Is.GreaterThan(4f));
    }

    [Test]
    public void TryBuildSinglePartLayout_CentresInTarget()
    {
        var defs = ItemAssemblyTestFixture.CreateDefinitionStore();
        var partId = new EntityId(Guid.NewGuid());
        var part = new ItemPartComponent(
            partId,
            new DefinitionId("finish_pick_head_small"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.5,
            height: 0.1,
            depth: 0.05);

        var ok = ItemAssemblyLayout.TryBuildSinglePartLayout(part, 64, 64, 0.85f, defs, out var entry);
        Assert.That(ok, Is.True);
        Assert.That(entry.ScreenX, Is.EqualTo(32f).Within(0.01f));
        Assert.That(entry.ScreenY, Is.EqualTo(32f).Within(0.01f));
    }
}

using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Items;
using System;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;

[TestFixture]
public sealed class ItemVisualCacheKeyTest
{
    [Test]
    public void Compute_NullOrEmpty_ReturnsEmpty()
    {
        Assert.That(ItemVisualCacheKey.Compute(null), Is.EqualTo(string.Empty));
        Assert.That(ItemVisualCacheKey.Compute(ItemAssemblyTestFixture.CreateEmptyItem()), Is.EqualTo(string.Empty));
    }

    [Test]
    public void Compute_IsStableForSameItemState()
    {
        var item = CreateItemWithOnePart();
        var a = ItemVisualCacheKey.Compute(item);
        var b = ItemVisualCacheKey.Compute(item);
        Assert.That(b, Is.EqualTo(a));
        Assert.That(a, Is.Not.Empty);
    }

    [Test]
    public void Compute_ChangesWhenTransformChanges()
    {
        var item = CreateItemWithOnePart();
        var before = ItemVisualCacheKey.Compute(item);
        foreach (var part in item.Parts.Values)
            part.Transform = part.Transform with { X = part.Transform.X + 0.01 };
        var after = ItemVisualCacheKey.Compute(item);
        Assert.That(after, Is.Not.EqualTo(before));
    }

    private static ItemInstance CreateItemWithOnePart()
    {
        var partId = EntityId.New();
        var item = new ItemInstance(
            ItemAssemblyTestFixture.TestSchema,
            ItemAssemblyTestFixture.TestDefinitionVersion,
            EntityId.New(),
            partId);
        item.Parts[partId] = new ItemPartComponent(
            partId,
            new DefinitionId("struct_handle"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.1,
            height: 0.2,
            depth: 0.05);
        item.RootPartId = partId;
        return item;
    }
}

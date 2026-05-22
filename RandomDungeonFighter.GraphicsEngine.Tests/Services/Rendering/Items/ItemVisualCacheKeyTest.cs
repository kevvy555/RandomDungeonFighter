using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Items;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;

[TestFixture]
public sealed class ItemVisualCacheKeyTest
{
    [Test]
    public void Compute_DifferentKeyGraphicTags_ProduceDifferentHashes()
    {
        var a = CreateKeyItem("KeyGraphic:0");
        var b = CreateKeyItem("KeyGraphic:2");

        var hashA = ItemVisualCacheKey.Compute(a);
        var hashB = ItemVisualCacheKey.Compute(b);

        Assert.That(hashA, Is.Not.Empty);
        Assert.That(hashB, Is.Not.Empty);
        Assert.That(hashA, Is.Not.EqualTo(hashB));
    }

    private static ItemInstance CreateKeyItem(string keyGraphicTag)
    {
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), EntityId.New());
        var partId = EntityId.New();
        item.Parts[partId] = new ItemPartComponent(
            partId,
            new DefinitionId("key"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.02,
            height: 0.03,
            depth: 0.01);
        item.Tags.Add("key");
        item.Tags.Add(keyGraphicTag);
        return item;
    }
}

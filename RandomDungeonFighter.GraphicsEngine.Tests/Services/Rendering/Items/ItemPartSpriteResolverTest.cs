using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Items;
using System;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;

[TestFixture]
public sealed class ItemPartSpriteResolverTest
{
    [Test]
    public void ResolveSpriteAssetPath_IsStablePerPartInstanceId()
    {
        var defs = ItemAssemblyTestFixture.CreateDefinitionStore();
        var cache = new ItemContentTextureCache(_ => null);
        var resolver = new ItemPartSpriteResolver(defs, cache);

        Assert.That(defs.TryGetPart(new DefinitionId("finish_blade_short"), out var partDef), Is.True);

        var partId = new EntityId(Guid.Parse("a2000000-0000-0000-0000-000000000002"));
        var part = new ItemPartComponent(
            partId,
            new DefinitionId("finish_blade_short"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.1,
            height: 0.5,
            depth: 0.02);

        var first = resolver.ResolveSpriteAssetPath(partDef, part);
        var second = resolver.ResolveSpriteAssetPath(partDef, part);

        Assert.That(first, Is.Not.Null.And.Not.Empty);
        Assert.That(second, Is.EqualTo(first));
        Assert.That(first, Does.StartWith("Images/Items/Parts/Finishing/"));
    }
}

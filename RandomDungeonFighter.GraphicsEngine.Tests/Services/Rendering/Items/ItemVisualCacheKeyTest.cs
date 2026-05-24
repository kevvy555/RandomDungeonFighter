using RandomDungeonFighter.GraphicsEngine.Rendering.Items;
using RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;

[TestFixture]
public sealed class ItemVisualCacheKeyTest
{
    [Test]
    public void Compute_EmptyItem_ReturnsEmpty()
    {
        Assert.That(ItemVisualCacheKey.Compute(ItemAssemblyTestFixture.CreateEmptyItem()), Is.Empty);
        Assert.That(ItemVisualCacheKey.Compute(null), Is.Empty);
    }

    [Test]
    public void Compute_SameItem_ProducesStableHash()
    {
        var item = ItemAssemblyTestFixture.CreateTwoPartSword();
        var a = ItemVisualCacheKey.Compute(item);
        var b = ItemVisualCacheKey.Compute(item);
        Assert.That(a, Is.EqualTo(b));
        Assert.That(a, Has.Length.EqualTo(64));
    }
}

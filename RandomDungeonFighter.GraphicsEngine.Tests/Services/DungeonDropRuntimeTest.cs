using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services;

[TestFixture]
public sealed class DungeonDropRuntimeTest
{
    [Test]
    public void EnsureItemVisualCache_CreatesCacheOnce()
    {
        var runtime = new DungeonDropRuntime();
        var defs = ItemAssemblyTestFixture.CreateDefinitionStore();

        runtime.EnsureItemVisualCache(defs);
        var first = runtime.ItemVisualCache;
        runtime.EnsureItemVisualCache(defs);
        var second = runtime.ItemVisualCache;

        Assert.That(first, Is.Not.Null);
        Assert.That(second, Is.SameAs(first));
    }

    [Test]
    public void DisposeItemVisualCache_ClearsCache()
    {
        var runtime = new DungeonDropRuntime();
        runtime.EnsureItemVisualCache(ItemAssemblyTestFixture.CreateDefinitionStore());
        runtime.DisposeItemVisualCache();
        Assert.That(runtime.ItemVisualCache, Is.Null);
    }
}

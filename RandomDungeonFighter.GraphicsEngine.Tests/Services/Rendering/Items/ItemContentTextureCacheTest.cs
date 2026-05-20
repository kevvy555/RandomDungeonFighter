using Microsoft.Xna.Framework.Graphics;
using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering.Items;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;

[TestFixture]
public sealed class ItemContentTextureCacheTest
{
    [Test]
    public void TryLoad_UsesInjectedLoaderBeforeCore()
    {
        var calls = new List<string>();
        var cache = new ItemContentTextureCache(path =>
        {
            calls.Add(path);
            return null;
        });

        _ = cache.TryLoad("Images/Items/Test");
        _ = cache.TryLoad("Images/Items/Test");

        Assert.That(calls, Has.Count.EqualTo(1));
        Assert.That(calls[0], Is.EqualTo("Images/Items/Test"));
    }

    [Test]
    public void TryLoad_ReturnsNullForEmptyPath()
    {
        var cache = new ItemContentTextureCache(_ => null);
        Assert.That(cache.TryLoad(null), Is.Null);
        Assert.That(cache.TryLoad(""), Is.Null);
    }
}

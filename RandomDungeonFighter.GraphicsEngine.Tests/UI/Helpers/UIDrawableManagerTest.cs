using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.Tests.UI.Helpers;

[TestFixture]
public sealed class UIDrawableManagerTest
{
    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void GetSprite_invalidAtlasPath_returns_null(string? atlasPath)
    {
        Assert.That(UIDrawableManager.GetSprite(atlasPath!, "any"), Is.Null);
    }

    [Test]
    public void GetNineSlice_nullAtlasOverload_returns_null()
    {
        Assert.That(UIDrawableManager.GetNineSlice((Nez.Sprites.SpriteAtlas)null!, "sprite", 1, 1, 1, 1), Is.Null);
    }
}

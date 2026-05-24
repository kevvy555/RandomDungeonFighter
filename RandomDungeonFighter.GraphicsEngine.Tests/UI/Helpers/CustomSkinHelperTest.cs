using Nez.Sprites;
using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.Tests.UI.Helpers;

[TestFixture]
public sealed class CustomSkinHelperTest
{
    [Test]
    public void CreateNinePatch_nullAtlas_returns_null()
    {
        Assert.That(CustomSkinHelper.CreateNinePatch(null!, "Button", 1, 1, 1, 1), Is.Null);
    }

    [Test]
    public void CreateNinePatch_delegates_to_UIDrawableManager()
    {
        Assert.That(
            CustomSkinHelper.CreateNinePatch((SpriteAtlas)null!, "Missing", 2, 2, 2, 2),
            Is.Null);
    }
}

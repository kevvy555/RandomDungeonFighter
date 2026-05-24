using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.Tests.UI.Helpers;

[TestFixture]
public sealed class UiAtlasManagerTest
{
    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void GetAtlas_invalidPath_returns_null_without_loading(string? path)
    {
        Assert.That(UiAtlasManager.GetAtlas(path!), Is.Null);
    }
}

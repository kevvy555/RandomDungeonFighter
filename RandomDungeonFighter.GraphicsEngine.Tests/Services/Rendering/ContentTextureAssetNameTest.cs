using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class ContentTextureAssetNameTest
{
    [TestCase(null, ExpectedResult = null)]
    [TestCase("", ExpectedResult = null)]
    [TestCase("   ", ExpectedResult = null)]
    public string? NormalizeForCompiledTexture_NullsAndWhitespace(string? raw)
        => ContentTextureAssetName.NormalizeForCompiledTexture(raw);

    [Test]
    public void NormalizeForCompiledTexture_StripsPngAndContentPrefix()
    {
        var n = ContentTextureAssetName.NormalizeForCompiledTexture(
            "Content/Images/Items/Parts/Augment/BlueGem.png");
        Assert.That(n, Is.EqualTo("Images/Items/Parts/Augment/BlueGem"));
    }

    [Test]
    public void NormalizeForCompiledTexture_ReplacesBackslashesAndUppercaseExtension()
    {
        var n = ContentTextureAssetName.NormalizeForCompiledTexture(
            @"Content\Images\Tiles\Rock.PNG");
        Assert.That(n, Is.EqualTo("Images/Tiles/Rock"));
    }

    [Test]
    public void NormalizeForCompiledTexture_LeavesExtensionlessPathsUnchanged()
    {
        var n = ContentTextureAssetName.NormalizeForCompiledTexture("Images/Tiles/Rock");
        Assert.That(n, Is.EqualTo("Images/Tiles/Rock"));
    }

    [Test]
    public void NormalizeForCompiledTexture_StripsXnbSuffix()
    {
        var n = ContentTextureAssetName.NormalizeForCompiledTexture("Images/Tiles/Rock.xnb");
        Assert.That(n, Is.EqualTo("Images/Tiles/Rock"));
    }
}

using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class ProceduralSplatMaskFactoryTest
{
    [Test]
    public void BuildAlphaMasks_InvalidSize_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProceduralSplatMaskFactory.BuildAlphaMasks(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProceduralSplatMaskFactory.BuildAlphaMasks(8, 0));
    }

    [Test]
    public void BuildAlphaMasks_DeterministicForSameSeed()
    {
        var a = ProceduralSplatMaskFactory.BuildAlphaMasks(16, 2, seedBase: 42);
        var b = ProceduralSplatMaskFactory.BuildAlphaMasks(16, 2, seedBase: 42);
        Assert.That(a.Length, Is.EqualTo(2));
        Assert.That(a[0], Is.EqualTo(b[0]));
        Assert.That(a[1], Is.EqualTo(b[1]));
    }

    [Test]
    public void BuildAlphaMasks_ContainsOpaquePixels()
    {
        var masks = ProceduralSplatMaskFactory.BuildAlphaMasks(24, 1, seedBase: 99);
        Assert.That(masks[0].Any(b => b == 255), Is.True);
    }
}

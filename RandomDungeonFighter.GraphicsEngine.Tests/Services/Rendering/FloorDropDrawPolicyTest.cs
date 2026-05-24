using RandomDungeonFighter.GraphicsEngine.Services.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class FloorDropDrawPolicyTest
{
    [Test]
    public void HashChunkSeed_IsStable()
    {
        var a = FloorDropDrawPolicy.HashChunkSeed(3.5f, 7.25f);
        var b = FloorDropDrawPolicy.HashChunkSeed(3.5f, 7.25f);
        Assert.That(a, Is.EqualTo(b));
    }

    [Test]
    public void ResolveSplatMaskIndex_ZeroVariants_ReturnsZero()
    {
        Assert.That(FloorDropDrawPolicy.ResolveSplatMaskIndex(1f, 2f, 0), Is.EqualTo(0));
    }

    [Test]
    public void ResolveSplatMaskIndex_InRange()
    {
        var index = FloorDropDrawPolicy.ResolveSplatMaskIndex(12f, 34f, FloorDropDrawPolicy.SplatVariants);
        Assert.That(index, Is.InRange(0, FloorDropDrawPolicy.SplatVariants - 1));
    }
}

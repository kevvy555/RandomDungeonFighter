using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Rendering;

[TestFixture]
public sealed class HeldItemLimbDisplayScaleTest
{
    [Test]
    public void FromPartScreenBounds_InvalidBounds_ReturnsOne()
    {
        Assert.That(HeldItemLimbDisplayScale.FromPartScreenBounds(0f, 0f, 0f, 1f), Is.EqualTo(1f));
        Assert.That(HeldItemLimbDisplayScale.FromPartScreenBounds(1f, 1f, 0f, 0f), Is.EqualTo(1f));
    }

    [Test]
    public void FromPartScreenBounds_100Square_MapsToOne()
    {
        var s = HeldItemLimbDisplayScale.FromPartScreenBounds(0f, 0f, 100f, 100f);
        Assert.That(s, Is.EqualTo(1f).Within(1e-5f));
    }

    [Test]
    public void FromPartScreenBounds_LargeBounds_IsNotClamped()
    {
        var s = HeldItemLimbDisplayScale.FromPartScreenBounds(0f, 0f, 500f, 500f);
        Assert.That(s, Is.EqualTo(5f).Within(1e-5f));
    }

    [Test]
    public void FromPartScreenBounds_TinyBounds_IsNotClamped()
    {
        var s = HeldItemLimbDisplayScale.FromPartScreenBounds(0f, 0f, 10f, 10f);
        Assert.That(s, Is.EqualTo(0.1f).Within(1e-5f));
    }
}

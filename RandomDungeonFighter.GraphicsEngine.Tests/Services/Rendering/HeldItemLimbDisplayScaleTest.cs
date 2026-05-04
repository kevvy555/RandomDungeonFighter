using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class HeldItemLimbDisplayScaleTest
{
    [Test]
    public void FromAssemblySpanAndTorsoWidth_InvalidInputs_ReturnsOne()
    {
        Assert.That(HeldItemLimbDisplayScale.FromAssemblySpanAndTorsoWidth(10f, 0f), Is.EqualTo(1f));
        Assert.That(HeldItemLimbDisplayScale.FromAssemblySpanAndTorsoWidth(0f, 100f), Is.EqualTo(1f));
    }

    [Test]
    public void FromAssemblySpanAndTorsoWidth_same_span_as_torso_is_one()
    {
        var s = HeldItemLimbDisplayScale.FromAssemblySpanAndTorsoWidth(100f, 100f);
        Assert.That(s, Is.EqualTo(1f).Within(1e-5f));
    }

    [Test]
    public void FromAssemblySpanAndTorsoWidth_larger_assembly_scales_linearly()
    {
        var s = HeldItemLimbDisplayScale.FromAssemblySpanAndTorsoWidth(200f, 100f);
        Assert.That(s, Is.EqualTo(2f).Within(1e-5f));
    }

    [Test]
    public void FromAssemblySpanAndTorsoWidth_smaller_assembly_below_one()
    {
        var s = HeldItemLimbDisplayScale.FromAssemblySpanAndTorsoWidth(50f, 100f);
        Assert.That(s, Is.EqualTo(0.5f).Within(1e-5f));
    }
}

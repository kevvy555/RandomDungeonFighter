using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class FloatingTextPolicyTest
{
    [Test]
    public void ComputeFadeAlpha_BelowWindow_ScalesDown()
    {
        Assert.That(FloatingTextPolicy.ComputeFadeAlpha(0.15f), Is.EqualTo(0.5f).Within(1e-4f));
        Assert.That(FloatingTextPolicy.ComputeFadeAlpha(0.5f), Is.EqualTo(1f));
    }

    [Test]
    public void ComputeHorizontalDrift_LeftIsNegative()
    {
        Assert.That(FloatingTextPolicy.ComputeHorizontalDrift(0.5f, driftLeft: true), Is.LessThan(0f));
        Assert.That(FloatingTextPolicy.ComputeHorizontalDrift(0.5f, driftLeft: false), Is.GreaterThan(0f));
    }

    [Test]
    public void ComputeVerticalRise_MovesUpward()
    {
        Assert.That(FloatingTextPolicy.ComputeVerticalRise(0.25f), Is.LessThan(0f));
    }
}

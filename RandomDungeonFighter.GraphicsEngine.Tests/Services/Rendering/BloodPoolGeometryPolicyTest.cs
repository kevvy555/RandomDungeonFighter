using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class BloodPoolGeometryPolicyTest
{
    [Test]
    public void ComputeMaxRadiusTiles_grows_with_sqrt_volume()
    {
        var small = BloodPoolGeometryPolicy.ComputeMaxRadiusTiles(0.1);
        var large = BloodPoolGeometryPolicy.ComputeMaxRadiusTiles(4.0);
        Assert.That(large, Is.GreaterThan(small));
    }

    [Test]
    public void RecalcGeometry_clamps_radius_and_extends_flow()
    {
        BloodPoolGeometryPolicy.RecalcGeometry(1.5, maxRadiusTiles: 10.0, out var radius, out var flow);
        Assert.That(radius, Is.GreaterThan(0f));
        Assert.That(flow, Is.GreaterThan(radius));
    }

    [Test]
    public void PoolsOverlap_false_for_different_depth_or_dungeon()
    {
        Assert.That(
            BloodPoolGeometryPolicy.PoolsOverlap(0, 0, 1f, 0, 0, 1f, aDepth: 0, bDepth: 1, aDungeon: 0, bDungeon: 0),
            Is.False);
    }

    [Test]
    public void IsDrainComplete_when_ratio_zero()
    {
        Assert.That(BloodPoolGeometryPolicy.IsDrainComplete(0.0), Is.True);
        Assert.That(BloodPoolGeometryPolicy.IsDrainComplete(0.01), Is.False);
    }
}

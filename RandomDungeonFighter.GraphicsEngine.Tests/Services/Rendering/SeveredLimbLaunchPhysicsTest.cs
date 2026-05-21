using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class SeveredLimbLaunchPhysicsTest
{
    [Test]
    public void ComputeIntensity_ClampsHighDamage()
    {
        var low = SeveredLimbLaunchPhysics.ComputeIntensity(5);
        var high = SeveredLimbLaunchPhysics.ComputeIntensity(500);
        Assert.That(high, Is.LessThanOrEqualTo(SeveredLimbLaunchPhysics.MaxIntensity));
        Assert.That(low, Is.GreaterThanOrEqualTo(SeveredLimbLaunchPhysics.MinIntensity));
        Assert.That(high, Is.GreaterThan(low));
    }

    [Test]
    public void ComputeLaunchVelocities_CapsHorizontalAndVertical()
    {
        var launch = SeveredLimbLaunchPhysics.ComputeLaunchVelocities(500, 1f, 0f, 1.0);
        Assert.That(Math.Abs(launch.VelocityX), Is.LessThanOrEqualTo(SeveredLimbLaunchPhysics.MaxHorizontalSpeed));
        Assert.That(launch.VelocityZ, Is.LessThanOrEqualTo(SeveredLimbLaunchPhysics.MaxUpwardVelocity));
    }

    [Test]
    public void ClampScreenDrift_LimitsOffsetFromSpawn()
    {
        const float tileSize = 64f;
        var maxPx = SeveredLimbLaunchPhysics.MaxScreenDriftTiles * tileSize;
        var (x, y) = SeveredLimbLaunchPhysics.ClampScreenDrift(100f, 200f, 100f + maxPx + 50f, 200f, tileSize);
        Assert.That(x - 100f, Is.EqualTo(maxPx).Within(0.01f));
        Assert.That(y, Is.EqualTo(200f));
    }
}

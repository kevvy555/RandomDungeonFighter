using NUnit.Framework;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine.Terrain;

public sealed class HeightTriangleDensityTest
{
    [Test]
    public void SteepOriginalSurfaceRemainsZeroAtColliderAndSolidBelow()
    {
        var density=new HeightTriangleDensity();
        density.Add(new(0,0,0),new(64,128,0),new(0,0,64));
        Assert.That(density.TrySample(new(32,64,12),out double on),Is.True);
        Assert.That(on,Is.EqualTo(0).Within(1e-9));
        Assert.That(density.TrySample(new(32,63,12),out double below),Is.True);
        Assert.That(below,Is.EqualTo(-1).Within(1e-9));
        Assert.That(density.TrySample(new(32,65,12),out double above),Is.True);
        Assert.That(above,Is.EqualTo(1).Within(1e-9));
        Assert.That(density.TrySample(new(80,0,80),out _),Is.False);
    }
}

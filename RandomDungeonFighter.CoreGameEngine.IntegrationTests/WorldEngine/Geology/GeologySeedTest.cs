using MineIT.WorldGeneration.Coordinates.Geometry;
using NUnit.Framework;
using WorldEngine.Geology;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine.Geology;
public sealed class GeologySeedTest
{
    [Test]
    public void StableNoiseIsIndependentOfQueryOrderAndSeedDomain()
    {
        var a=new GeologySeed(1729,"planet-a",1);
        var b=new GeologySeed(1729,"planet-a",1);
        var p=new Vector3D(-16.25,1024.5,33);
        // Versioned golden fixture for stable signed coordinate encoding.
        Assert.That(a.Hash("fold",-1,2,3),Is.EqualTo(0x892c0436234d8ce0UL));
        var before=a.Noise("fold",p,100);
        _=b.Noise("unrelated",new(900,80,-12),100);
        Assert.That(b.Noise("fold",p,100),Is.EqualTo(before));
        Assert.That(a.Hash("fold",-1,2,3),Is.Not.EqualTo(a.Hash("uplift",-1,2,3)));
        Assert.That(a.Hash("fold",-1,2,3),Is.Not.EqualTo((a with {PlanetGenerationVersion=2}).Hash("fold",-1,2,3)));
        Assert.That(a.Hash("fold",-1,2,3),Is.Not.EqualTo((a with {PlanetSeed=1730}).Hash("fold",-1,2,3)));
        Assert.That(a.Hash("fold",-1,2,3),Is.Not.EqualTo((a with {PlanetId="planet-b"}).Hash("fold",-1,2,3)));
    }
    [Test]
    public void NoiseCrossesSignedLatticeBoundariesContinuously()
    {
        var seed=new GeologySeed(3,"p",1);
        var a=seed.Noise("layer",new(-100.0001,2,3),100);
        var b=seed.Noise("layer",new(-99.9999,2,3),100);
        Assert.That(a,Is.InRange(0d,1d));
        Assert.That(b,Is.EqualTo(a).Within(1e-6));
    }
}

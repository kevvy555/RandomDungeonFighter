using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration.Noise;

public sealed class SurfaceNoiseSamplerTest
{
    [TestCase(SurfaceNoiseAlgorithm.OpenSimplex2)]
    [TestCase(SurfaceNoiseAlgorithm.Perlin)]
    [TestCase(SurfaceNoiseAlgorithm.Cellular)]
    public void FieldIsDeterministicBoundedAndSeedDependent(SurfaceNoiseAlgorithm algorithm)
    {
        var settings=new SurfaceNoiseFieldSettings(42,algorithm,8,4,SurfaceNoiseFractal.Fbm,.4f);
        var positions=Enumerable.Range(-12,25).Select(i=>new Vector3(i*.037f,i*.019f,-i*.041f)).ToArray();
        var a=new SurfaceNoiseSampler(settings);var b=new SurfaceNoiseSampler(settings);
        var c=new SurfaceNoiseSampler(settings with {Seed=43});
        var expected=positions.Select(a.Sample).ToArray();
        Assert.That(expected.All(v=>float.IsFinite(v)&&v>=-1&&v<=1),Is.True);
        Assert.That(positions.Reverse().Select(b.Sample).Reverse(),Is.EqualTo(expected));
        Assert.That(positions.Select(c.Sample),Is.Not.EqualTo(expected));
        Assert.That(expected.Distinct().Count(),Is.GreaterThan(1));
    }

    [Test]
    public void PerlinOriginAndDifferentFractalAndWarpSettings()
    {
        var settings=new SurfaceNoiseFieldSettings(42,SurfaceNoiseAlgorithm.Perlin,1,1);
        Assert.That(new SurfaceNoiseSampler(settings).Sample(Vector3.Zero),Is.Zero.Within(1e-6f));
        var positions=Enumerable.Range(1,12).Select(i=>new Vector3(i*.13f,-i*.07f,i*.21f)).ToArray();
        var basic=positions.Select(new SurfaceNoiseSampler(settings).Sample).ToArray();
        Assert.That(positions.Select(new SurfaceNoiseSampler(settings with {Octaves=5}).Sample),Is.Not.EqualTo(basic));
        Assert.That(positions.Select(new SurfaceNoiseSampler(settings with {Fractal=SurfaceNoiseFractal.Ridged}).Sample),Is.Not.EqualTo(basic));
        Assert.That(positions.Select(new SurfaceNoiseSampler(settings with {Warp=.7f}).Sample),Is.Not.EqualTo(basic));
    }

    [Test]
    public void InvalidFieldAndCoordinateSettingsAreRejected()
    {
        var s=new SurfaceNoiseFieldSettings(42);
        Assert.Throws<ArgumentOutOfRangeException>(()=>new SurfaceNoiseSampler(s with {Frequency=float.NaN}));
        Assert.Throws<ArgumentOutOfRangeException>(()=>new SurfaceNoiseSampler(s with {Octaves=0}));
        Assert.Throws<ArgumentOutOfRangeException>(()=>new SurfaceNoiseSampler(s with {Warp=1.1f}));
        var field=new SurfaceNoiseSampler(s);
        Assert.Throws<ArgumentOutOfRangeException>(()=>field.Sample(new Vector3(float.PositiveInfinity,0,0)));
        Assert.Throws<ArgumentOutOfRangeException>(()=>field.Sample(new Vector3(float.MaxValue,0,0)));
    }
}

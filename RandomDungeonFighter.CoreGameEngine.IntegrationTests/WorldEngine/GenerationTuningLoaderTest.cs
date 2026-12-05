using NUnit.Framework;
using WorldEngine.Generation;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class GenerationTuningLoaderTest
{
    [Test]
    public void ReadsSectionsAndEnforcesFeatureDependencies()
    {
        var root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllText(Path.Combine(root,"generation-feature-flags.json"),"""{"enableHeightHills":false,"enableHeightBroadHills":true}""");
            File.WriteAllText(Path.Combine(root,"generation-elevation.json"),"""{"samplesPerFace":123}""");
            File.WriteAllText(Path.Combine(root,"generation-universe.json"),"""{"defaultMetallicity":0.7}""");
            File.WriteAllText(Path.Combine(root,"generation-galaxy.json"),"""{"richnessBlendFactor":0.25}""");
            File.WriteAllText(Path.Combine(root,"generation-planet.json"),"""{"chainA":{"ageDecayDivisor":12}}""");
            var tuning=GenerationTuningLoader.Load(root);
            Assert.That(tuning.FeatureFlags.EnableHeightBroadHills,Is.False);
            Assert.That(tuning.SeaLevelCalibration.SamplesPerFace,Is.EqualTo(123));
            Assert.That(tuning.Universe.DefaultMetallicity,Is.EqualTo(.7));
            Assert.That(tuning.Galaxy.RichnessBlendFactor,Is.EqualTo(.25));
            Assert.That(tuning.DerivedChains.ChainA.AgeDecayDivisor,Is.EqualTo(12));
            File.Delete(Path.Combine(root,"generation-planet.json"));
            Assert.Throws<FileNotFoundException>(()=>GenerationTuningLoader.Load(root));
        }
        finally { Directory.Delete(root,true); }
    }
}

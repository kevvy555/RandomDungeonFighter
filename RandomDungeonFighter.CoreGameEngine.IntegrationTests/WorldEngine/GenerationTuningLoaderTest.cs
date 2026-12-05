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
            File.WriteAllText(Path.Combine(root,"generation-feature-flags.json"),"""{"3_enable_Height_Hills":false,"3a_enable_Height_BroadHills_needs_3":true,"9_enable_Elevation_PlacedMountains":false,"10_enable_Elevation_PlacedBasins_needs_9":true}""");
            File.WriteAllText(Path.Combine(root,"generation-elevation.json"),"""{"samplesPerFace":123}""");
            File.WriteAllText(Path.Combine(root,"generation-universe.json"),"""{"defaultMetallicity":0.7}""");
            File.WriteAllText(Path.Combine(root,"generation-galaxy.json"),"""{"richnessBlendFactor":0.25}""");
            File.WriteAllText(Path.Combine(root,"generation-planet.json"),"""{"chainA":{"ageDecayDivisor":12}}""");
            var tuning=GenerationTuningLoader.Load(root);
            Assert.That(tuning.FeatureFlags.EnableHeightBroadHills,Is.False);
            Assert.That(tuning.FeatureFlags.EnableElevationPlacedMountains,Is.False);
            Assert.That(tuning.FeatureFlags.EnableElevationPlacedBasins,Is.False);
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

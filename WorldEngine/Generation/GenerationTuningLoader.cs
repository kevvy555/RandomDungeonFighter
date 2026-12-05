using System.Text.Json;
using MineIT.WorldGeneration.Planet.Calibration;
using MineIT.WorldGeneration.Planet.Create;
using MineIT.WorldGeneration.Planet.Derived;
using MineIT.WorldGeneration.Planet.Profiles;

namespace WorldEngine.Generation;

/// <summary>Loads the imported MineIT generation sections directly into their engine-neutral contracts.
/// Mirrors PlanetCreateTuningMapper without importing unrelated MineIT game rules.</summary>
public static class GenerationTuningLoader
{
    public static PlanetCreateTuning Load(string root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        var options=new JsonSerializerOptions {PropertyNameCaseInsensitive=true};
        T Read<T>(string name) where T:class
        {
            var path=Path.Combine(root,name);
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path),options)
                ??throw new InvalidDataException("Empty generation tuning section: "+path);
        }
        var derived=Read<PlanetDerivedChainTuning>("generation-planet.json");
        if(derived.ChainA is null||derived.ChainB is null||derived.ChainD is null||derived.ChainE is null||
           derived.LifeFeasibility is null||derived.ProvisionalSeaLevel is null||derived.PlanetSize is null)
            throw new InvalidDataException("Planet derived tuning contains null sections.");
        var elevation=Read<SeaLevelCalibrationTuning>("generation-elevation.json");
        if(elevation.SamplesPerFace<=0)throw new InvalidDataException("Sea calibration requires positive samples per face.");
        return new PlanetCreateTuning
        {
            FeatureFlags=Read<TerrainGenerationFeatureFlags>("generation-feature-flags.json").WithDependenciesEnforced(),
            SeaLevelCalibration=elevation,
            Universe=Read<UniverseGenerationTuning>("generation-universe.json"),
            Galaxy=Read<GalaxyGenerationTuning>("generation-galaxy.json"),
            DerivedChains=derived
        };
    }
}

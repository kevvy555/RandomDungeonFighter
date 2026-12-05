using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Planet.Profiles;

namespace MineIT.WorldGeneration.Terrain.Height;

internal static class TerrainHeightEvaluation
{
    internal static TerrainNoiseLayerEvaluation EvaluateNoiseLayers(PlanetDefinition planet, Vector3D unitDirection)
    {
        var flags = planet.ResolvedFeatureFlags;
        var seed = planet.Terrain.Seed;
        var profile = planet.Terrain.Profile;
        var radius = planet.RadiusMeters;
        var sampleDirection = ResolveWarpedDirection(planet, unitDirection);

        var continental = SampleContinentalNoise(planet, sampleDirection);
        var hills = TerrainNoiseSampler.SampleFractalNoise(sampleDirection, radius, profile.HillWavelengthMeters, octaves: 3, persistence: 0.5, lacunarity: 2.15, seed + 211);
        var rollingHills = TerrainNoiseSampler.SampleFractalNoise(sampleDirection, radius, profile.RollingHillWavelengthMeters, octaves: 3, persistence: 0.44, lacunarity: 2.0, seed + 313);
        var localHills = TerrainNoiseSampler.SampleFractalNoise(sampleDirection, radius, profile.LocalHillWavelengthMeters, octaves: 2, persistence: 0.40, lacunarity: 2.0, seed + 317);
        var roughness = TerrainNoiseSampler.SampleFractalNoise(sampleDirection, radius, profile.SurfaceRoughnessWavelengthMeters, octaves: 2, persistence: 0.44, lacunarity: 2.3, seed + 319);
        var mountainMask = Saturate((TerrainNoiseSampler.SampleRidgedNoise(sampleDirection, radius, profile.MountainMaskWavelengthMeters, octaves: 3, persistence: 0.55, lacunarity: 2.0, seed + 401) - 0.12d) * 1.7d);
        var mountainRidges = TerrainNoiseSampler.SampleRidgedNoise(sampleDirection, radius, profile.MountainRidgeWavelengthMeters, octaves: 4, persistence: 0.58, lacunarity: 2.1, seed + 503);
        var basinMask = Saturate((0.1d - TerrainNoiseSampler.SampleFractalNoise(sampleDirection, radius, profile.BasinWavelengthMeters, octaves: 3, persistence: 0.48, lacunarity: 2.0, seed + 601)) * 4.4d);
        var basinDetail = Normalize01(TerrainNoiseSampler.SampleFractalNoise(sampleDirection, radius, profile.BasinWavelengthMeters * 0.28d, octaves: 2, persistence: 0.52, lacunarity: 2.0, seed + 701));

        var continentalMeters = flags.EnableHeightContinentalMacro
            ? continental * profile.ContinentalAmplitudeMeters
            : 0d;
        var hillMask = 0.45d + (0.55d * Normalize01(continental));
        var hillMeters = flags.EnableHeightBroadHills
            ? hills * profile.HillAmplitudeMeters * hillMask
            : 0d;
        var rollingHillMeters = flags.EnableHeightRollingHills
            ? rollingHills * profile.RollingHillAmplitudeMeters
            : 0d;
        var localHillMeters = flags.EnableHeightLocalHills
            ? localHills * profile.LocalHillAmplitudeMeters
            : 0d;

        var hillRegion = HillRegionGainEvaluation.Resolve(planet, sampleDirection, continentalMeters);
        var hillRegionGain = hillRegion.Gain;
        if (hillRegionGain != 1d)
        {
            hillMeters *= hillRegionGain;
            rollingHillMeters *= hillRegionGain;
        }

        // Whole-planet billow is the primary hill relief. When the hill-country field is active,
        // attenuate fractal broad/rolling/local so field-axis packing/height/steepness stay readable.
        var hillCountryField = HillCountryFieldEvaluation.Evaluate(planet, sampleDirection, hillRegion);
        if (hillCountryField.IsActive)
        {
            hillMeters *= profile.HillCountryBroadHillAttenuation;
            rollingHillMeters *= TerrainTuning.HillCountryRollingHillAttenuation;
            localHillMeters *= TerrainTuning.HillCountryLocalHillAttenuation;
        }

        var hillCountryBump = flags.EnableHeightHillCountry && hillCountryField.IsActive
            ? HillCountryBumpEvaluation.EvaluateDetail(planet, sampleDirection, hillCountryField)
            : default;
        var hillCountryBumpMeters = hillCountryBump.BumpMeters;
        var hillCountryMicroMeters = flags.EnableHeightHillCountryMicroRelief && hillCountryField.IsActive
            ? HillCountryMicroReliefEvaluation.Evaluate(planet, sampleDirection, hillCountryField, hillCountryBump)
            : 0d;

        if (flags.EnableHeightVolcanicShelfDampening && flags.EnableHeightHills)
            ApplyVolcanicShelfHillDampening(planet, continental, mountainMask, ref rollingHillMeters, ref localHillMeters);

        var roughnessMultiplier = ResolveRoughnessMultiplier(mountainMask, basinMask, hillMask);
        var roughnessMeters = flags.EnableHeightSurfaceRoughness
            ? roughness * profile.SurfaceRoughnessAmplitudeMeters * roughnessMultiplier
            : 0d;

        var mountainMeters = flags.EnableHeightProceduralMountains
            ? Math.Pow(Saturate(mountainRidges), profile.MountainSharpness) * profile.MountainAmplitudeMeters * mountainMask
            : 0d;
        var basinMeters = flags.EnableHeightProceduralBasins
            ? basinMask * (24d + (basinDetail * profile.BasinDepthMeters))
            : 0d;
        var height = continentalMeters
            + hillMeters
            + rollingHillMeters
            + localHillMeters
            + hillCountryBumpMeters
            + hillCountryMicroMeters
            + roughnessMeters
            + mountainMeters
            - basinMeters;

        var debug = new SurfaceDebugValues(
            ContinentalMask: Normalize01(continental),
            MountainMask: mountainMask,
            MountainRidge: mountainRidges,
            BasinMask: basinMask,
            RollingHillNoise: rollingHills,
            LocalHillNoise: localHills,
            RoughnessNoise: roughness,
            TemperatureC: 0d,
            TemperatureBand: TemperatureBand.Mild,
            LatitudeTemperatureModifier: 0d,
            ElevationTemperatureModifier: 0d,
            RegionalTemperatureModifier: 0d,
            VolcanicTemperatureModifier: 0d,
            Moisture: 0d,
            WaterPresence: 0d,
            MoistureBand: MoistureBand.Moderate,
            BasinMoistureContribution: 0d,
            RainfallMoistureContribution: 0d,
            EvaporationMoisturePenalty: 0d,
            TemperatureMoisturePenalty: 0d,
            IceCoverage: 0d);

        return new TerrainNoiseLayerEvaluation(
            height,
            debug,
            mountainMask,
            basinMask,
            hillMask,
            hillRegionGain,
            NoiseMountainMeters: mountainMeters,
            BroadHillMeters: hillMeters,
            RollingHillMeters: rollingHillMeters,
            LocalHillMeters: localHillMeters,
            HillCountryBumpMeters: hillCountryBumpMeters,
            HillCountryMicroMeters: hillCountryMicroMeters,
            BasinMeters: basinMeters);
    }

    /// <summary>
    /// Macro continental crust shelf height for land/ocean layout and sea-level calibration.
    /// Excludes hills, roughness, mountains, and procedural basins.
    /// </summary>
    internal static double EvaluateMacroShelfHeightMeters(PlanetDefinition planet, Vector3D unitDirection)
    {
        var flags = planet.ResolvedFeatureFlags;
        if (!flags.EnableHeightContinentalMacro)
            return 0d;

        var profile = planet.Terrain.Profile;
        var sampleDirection = ResolveWarpedDirection(planet, unitDirection);
        var continental = SampleContinentalNoise(planet, sampleDirection);
        var baseShelfMeters = continental * profile.ContinentalAmplitudeMeters;
        if (!flags.EnableOceanOpenWater)
            return baseShelfMeters;

        var coastalDetail = SampleCoastalDetailNoise(planet, sampleDirection);
        var distanceFromSea = Math.Abs(baseShelfMeters - profile.SeaLevelMeters);
        var falloff = 1d - Smoothstep(0d, TerrainTuning.CoastalDetailFalloffMeters, distanceFromSea);
        return baseShelfMeters + (coastalDetail * falloff);
    }

    /// <summary>
    /// Cheap height estimate for coarse feature-placement grids. Uses continental shelf noise and,
    /// only when near sea level, broad hills. Avoids mountains, basins, roughness, and local detail.
    /// </summary>
    internal static double EvaluateMacroPlacementHeightMeters(PlanetDefinition planet, Vector3D unitDirection)
    {
        var flags = planet.ResolvedFeatureFlags;
        var profile = planet.Terrain.Profile;
        var sampleDirection = ResolveWarpedDirection(planet, unitDirection);

        var continental = SampleContinentalNoise(planet, sampleDirection);
        var continentalMeters = flags.EnableHeightContinentalMacro
            ? continental * profile.ContinentalAmplitudeMeters
            : 0d;

        var seaLevel = profile.SeaLevelMeters;
        var shallowBand = profile.HillAmplitudeMeters + profile.RollingHillAmplitudeMeters;
        if (!flags.EnableHeightHills)
            return continentalMeters;

        if (continentalMeters < seaLevel - shallowBand - TerrainTuning.UnderwaterBasinFastRejectMarginMeters)
            return continentalMeters;

        var seed = planet.Terrain.Seed;
        var radius = planet.RadiusMeters;
        var hills = TerrainNoiseSampler.SampleFractalNoise(
            sampleDirection,
            radius,
            profile.HillWavelengthMeters,
            octaves: 4,
            persistence: 0.5,
            lacunarity: 2.15,
            seed + 211);
        var rollingHills = TerrainNoiseSampler.SampleFractalNoise(
            sampleDirection,
            radius,
            profile.RollingHillWavelengthMeters,
            octaves: 4,
            persistence: 0.48,
            lacunarity: 2.1,
            seed + 313);

        var hillMask = 0.45d + (0.55d * Normalize01(continental));
        var hillMeters = flags.EnableHeightHills
            ? hills * profile.HillAmplitudeMeters * hillMask
            : 0d;
        var rollingHillMeters = flags.EnableHeightHills
            ? rollingHills * profile.RollingHillAmplitudeMeters
            : 0d;

        var hillRegionGain = HillRegionGainEvaluation.Evaluate(planet, sampleDirection, continentalMeters);
        if (hillRegionGain != 1d)
        {
            hillMeters *= hillRegionGain;
            rollingHillMeters *= hillRegionGain;
        }

        return continentalMeters + hillMeters + rollingHillMeters;
    }

    internal static double EvaluateOceanBathymetryMeters(
        PlanetDefinition planet,
        Vector3D unitDirection,
        double subSeaDepthMeters,
        double macroShelfHeightMeters,
        double seaLevelMeters)
    {
        var flags = planet.ResolvedFeatureFlags;
        if (!flags.HasAnyOceanBathymetry)
            return 0d;

        var profile = planet.Terrain.Profile;
        if (profile.OceanBathymetryAmplitudeMeters <= 0d || subSeaDepthMeters <= 0d)
            return 0d;

        if (planet.TectonicLayout.PlateCount >= 2)
            return OceanBathymetryEvaluation.EvaluateMultiZone(
                planet,
                unitDirection,
                subSeaDepthMeters,
                macroShelfHeightMeters,
                seaLevelMeters,
                flags);

        return OceanBathymetryEvaluation.EvaluateLegacyNoise(
            planet,
            unitDirection,
            subSeaDepthMeters,
            macroShelfHeightMeters,
            seaLevelMeters,
            flags);
    }

    internal static bool IsOpenOceanCandidate(
        double macroShelfHeightMeters,
        double seaLevelMeters,
        BasinHeightContributionResult basinContribution) =>
        macroShelfHeightMeters < seaLevelMeters && !basinContribution.InDepression;

    private static Vector3D ResolveWarpedDirection(PlanetDefinition planet, Vector3D unitDirection)
    {
        var flags = planet.ResolvedFeatureFlags;
        return flags.EnableHeightDomainWarp
            ? TerrainNoiseSampler.Warp(unitDirection, planet.RadiusMeters, planet.Terrain.Seed, planet.Terrain.Profile)
            : unitDirection;
    }

    private static double SampleContinentalNoise(PlanetDefinition planet, Vector3D sampleDirection)
    {
        var profile = planet.Terrain.Profile;
        var seed = planet.Terrain.Seed;
        var radius = planet.RadiusMeters;
        return TerrainNoiseSampler.SampleFractalNoise(
            sampleDirection,
            radius,
            profile.ContinentalWavelengthMeters,
            octaves: profile.ContinentalShelfOctaves,
            persistence: profile.ContinentalShelfPersistence,
            lacunarity: TerrainTuning.ContinentalShelfLacunarity,
            seed + 101);
    }

    private static double SampleCoastalDetailNoise(PlanetDefinition planet, Vector3D sampleDirection)
    {
        var seed = planet.Terrain.Seed;
        var radius = planet.RadiusMeters;
        return TerrainNoiseSampler.SampleFractalNoise(
            sampleDirection,
            radius,
            TerrainTuning.CoastalDetailWavelengthMeters,
            octaves: 3,
            persistence: 0.52,
            lacunarity: 2.1,
            seed + 109) * TerrainTuning.CoastalDetailAmplitudeMeters;
    }

    internal static FeatureMountainContribution EvaluateFeatureMountainContribution(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        SurfaceSampleRequest request,
        Vector3D unitDirection,
        SurfaceFeatureLocalCoordinates local,
        long? excludeFeatureId = null)
    {
        var parameters = MountainRangeArchetypeParameters.Get(planet);
        var contributions = new List<MountainRangeContribution>();

        foreach (var range in mountainRanges.GetNearbyMountainRanges(request))
        {
            if (range.SpineUnitDirections.Count < 2 && range.Face != local.Face)
                continue;

            if (excludeFeatureId.HasValue && range.FeatureId == excludeFeatureId.Value)
                continue;

            var contribution = MountainRangeEvaluator.EvaluateRange(
                planet,
                unitDirection,
                range,
                local.LocalXMeters,
                local.LocalZMeters);
            if (contribution.Meters > 0.01d)
                contributions.Add(contribution);
        }

        if (contributions.Count == 0)
            return FeatureMountainContribution.None;

        contributions.Sort((left, right) => right.Meters.CompareTo(left.Meters));
        var primary = contributions[0];
        if (contributions.Count == 1)
            return new FeatureMountainContribution(primary.Meters, primary.UpliftMask);

        var secondary = 0d;
        var secondaryMask = 0d;
        for (var i = 1; i < contributions.Count; i++)
        {
            secondary += contributions[i].Meters * contributions[i].UpliftMask;
            secondaryMask = Math.Max(secondaryMask, contributions[i].UpliftMask);
        }

        var cappedSecondary = Math.Min(
            secondary * parameters.OverlapBlend,
            primary.Meters * parameters.MaxSecondaryFraction);
        var total = primary.Meters + cappedSecondary;
        var mask = Math.Min(1d, primary.UpliftMask + (secondaryMask * parameters.OverlapBlend));
        return new FeatureMountainContribution(total, mask);
    }

    private static void ApplyVolcanicShelfHillDampening(
        PlanetDefinition planet,
        double continental,
        double mountainMask,
        ref double rollingHillMeters,
        ref double localHillMeters)
    {
        if (!PlanetTypeGameplayMapping.IsVolcanicBranch(planet.PlanetType) || mountainMask >= 0.35d)
            return;

        var continental01 = Normalize01(continental);
        var shelfPlateau = Smoothstep(0.25d, 0.55d, continental01) * (1d - Smoothstep(0.65d, 0.90d, continental01));
        if (shelfPlateau <= 0.2d)
            return;

        var dampen = 0.35d + (0.20d * shelfPlateau);
        rollingHillMeters *= dampen;
        localHillMeters *= dampen;
    }

    private static double Smoothstep(double edge0, double edge1, double value)
    {
        var t = Saturate((value - edge0) / Math.Max(edge1 - edge0, 1e-9));
        return t * t * (3d - (2d * t));
    }

    private static double ResolveRoughnessMultiplier(double mountainMask, double basinMask, double hillMask)
    {
        if (basinMask > 0.45d)
            return 0.25d;

        if (mountainMask > 0.55d)
            return 1.2d;

        if (hillMask > 0.65d)
            return 0.75d;

        return 0.4d;
    }

    private static double Saturate(double value) => Math.Clamp(value, 0d, 1d);

    private static double Normalize01(double value) => (value + 1d) * 0.5d;
}

using MineIT.WorldGeneration.Maps.Coastal;
using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Planet.Profiles.Tuning;
using MineIT.WorldGeneration.Terrain.Coastal;
using MineIT.WorldGeneration.Terrain.Cover;
using MineIT.WorldGeneration.Terrain.Geology;
using MineIT.WorldGeneration.Terrain.Height;
using MineIT.WorldGeneration.Terrain.Hydrology;
using MineIT.WorldGeneration.Terrain.Hydrology.Inland;
using MineIT.WorldGeneration.Terrain.Features.Rifts;

namespace MineIT.WorldGeneration.Terrain.Sampling;

/// <summary>
/// End-to-end coordinator for a single surface sample. Called from
/// <see cref="ProceduralSurfaceProvider"/> after planet-id validation.
/// Runs four sequential stages: coordinates → height → hydrology/climate → classification.
/// </summary>
internal sealed class SurfaceSamplePipeline
{
    private readonly PlanetDefinition _planet;
    private readonly TerrainGenerationFeatureFlags _featureFlags;
    private readonly IMountainRangeFeatureProvider _mountainRanges;
    private readonly IRiftValleyFeatureProvider _riftValleys;
    private readonly IBasinFeatureProvider _basins;
    private readonly IInlandHydrologyProvider _inlandHydrology;
    private readonly SurfaceBiomeCalibratedThresholds _biomeThresholds;
    private readonly TemperatureMapEvaluator _temperatureEvaluator;
    private readonly MoistureMapEvaluator _moistureEvaluator;
    private readonly CoastalMapEvaluator _coastalEvaluator = new();

    public SurfaceSamplePipeline(
        PlanetDefinition planet,
        IMountainRangeFeatureProvider mountainRanges,
        IRiftValleyFeatureProvider riftValleys,
        IBasinFeatureProvider basins,
        IInlandHydrologyProvider inlandHydrology,
        SurfaceBiomeCalibratedThresholds biomeThresholds,
        TemperatureMapEvaluator temperatureEvaluator,
        MoistureMapEvaluator moistureEvaluator)
    {
        _planet = planet;
        _featureFlags = planet.ResolvedFeatureFlags;
        _mountainRanges = mountainRanges;
        _riftValleys = riftValleys;
        _basins = basins;
        _inlandHydrology = inlandHydrology;
        _biomeThresholds = biomeThresholds;
        _temperatureEvaluator = temperatureEvaluator;
        _moistureEvaluator = moistureEvaluator;
    }

    /// <summary>
    /// Produces a complete <see cref="SurfaceSample"/> for one cube-sphere address.
    /// Each stage depends on the previous: height feeds water/climate; both feed classification.
    /// </summary>
    public SurfaceSample Sample(
        CubeSphereSurfaceAddress address,
        bool includeSlope,
        bool includeInlandHydrology = true)
    {
        var stages = SampleGridCellStages(address, includeInlandHydrology);
        var slope = includeSlope && stages.Climate.Water.WaterDepthMeters <= TerrainTuning.DeepWaterDepthMeters
            ? EstimateSlope(stages.Coordinates.UnitDirection)
            : 0d;
        return AssembleFromStages(stages, slope);
    }

    /// <summary>
    /// Height + hydrology/climate without slope-dependent classification — used by chunk grid sampling before Rule 7C bake.
    /// </summary>
    internal SurfaceGridCellSampleStages SampleGridCellStages(
        CubeSphereSurfaceAddress address,
        bool includeInlandHydrology = true)
    {
        SurfaceSampleCoordinates coords = ResolveCoordinates(address, includeSlope: false);
        SurfaceSampleHeightStageResult height = EvaluateHeight(coords);
        SurfaceSampleHydrologyClimateStageResult climate = EvaluateHydrologyAndClimate(
            height,
            coords,
            includeInlandHydrology);
        return new SurfaceGridCellSampleStages(coords, height, climate);
    }

    /// <summary>
    /// Classifies and assembles a sample from cached grid stages and a precomputed slope (baked or procedural).
    /// </summary>
    internal SurfaceSample AssembleFromStages(SurfaceGridCellSampleStages stages, double slopeMeters)
    {
        SurfaceSampleClassificationStageResult classification = ClassifySurface(
            stages.Height,
            stages.Climate,
            stages.Coordinates,
            slopeMeters);
        return AssembleSurfaceSample(stages.Height, stages.Climate, classification, stages.Coordinates);
    }

    /// <summary>
    /// Stage 1 — Projects the address into the two coordinate spaces used downstream:
    /// unit-sphere direction (spherical noise, climate maps) and local face meters (features).
    /// Address elevation is ignored; height is computed procedurally in stage 2.
    /// </summary>
    private SurfaceSampleCoordinates ResolveCoordinates(CubeSphereSurfaceAddress address, bool includeSlope)
    {
        SurfaceSampleRequest sampleRequest = new(_planet.PlanetId, address, includeSlope);
        // Map cube-face (U,V) to a normalized direction on the unit sphere for noise and climate sampling.
        Vector3D unitDirection = CubeSphereProjection.ToUnitSphere(address);
        // Convert the same address to face-local X/Z meters for mountain and basin feature lookup.
        SurfaceFeatureLocalCoordinates local = SurfaceFeatureLocalCoordinatesConverter.FromAddress(address, _planet.RadiusMeters);
        return new SurfaceSampleCoordinates(sampleRequest, unitDirection, local);
    }

    /// <summary>
    /// Stage 2 — Builds final terrain height by layering procedural noise, deterministic
    /// features, and bathymetry. Order matters: suppress procedural mountains before basins,
    /// apply basin depression, then add placed mountain uplift, then deepen open ocean.
    /// </summary>
    // RDF lab adapter: expose the identical canonical height stage without climate/classification.
    internal double SampleHeight(CubeSphereSurfaceAddress address)=>
        EvaluateHeight(ResolveCoordinates(address,false)).HeightMeters;

    private SurfaceSampleHeightStageResult EvaluateHeight(SurfaceSampleCoordinates coords)
    {
        TerrainNoiseLayerEvaluation evaluation = TerrainHeightEvaluation.EvaluateNoiseLayers(_planet, coords.UnitDirection);
        double macroShelfHeightMeters = TerrainHeightEvaluation.EvaluateMacroShelfHeightMeters(_planet, coords.UnitDirection);

        FeatureMountainContribution featureMountains = _featureFlags.EnableElevationPlacedMountains
            ? TerrainHeightEvaluation.EvaluateFeatureMountainContribution(
                _planet,
                _mountainRanges,
                coords.SampleRequest,
                coords.UnitDirection,
                coords.Local)
            : FeatureMountainContribution.None;

        PlanetTerrainProfile profile = _planet.Terrain.Profile;
        double height = _featureFlags.EnableElevationPlacedMountains
            ? SurfaceRules1Through6HeightEvaluator.ApplyProceduralMountainSuppression(
                evaluation,
                featureMountains.UpliftMask,
                profile.MountainRangeFrequency,
                _planet)
            : evaluation.HeightMeters;

        BasinHeightContributionResult basinContribution = _featureFlags.EnableElevationPlacedBasins
            ? BasinHeightContribution.Evaluate(_basins.GetNearbyBasins(coords.SampleRequest), coords.Local)
            : default;

        if (_featureFlags.EnableElevationPlacedBasins)
            height = ApplyBasinToHeight(height, basinContribution, evaluation.BasinMeters);

        if (_featureFlags.EnableElevationPlacedMountains)
        {
            var riftContribution = RiftValleyHeightContribution.Evaluate(
                _planet,
                _riftValleys,
                coords.SampleRequest,
                coords.UnitDirection);
            height -= riftContribution.DepressionMeters;
        }

        if (_featureFlags.EnableElevationPlacedMountains)
            height += featureMountains.Meters;

        double seaLevel = profile.SeaLevelMeters;
        if (_featureFlags.EnableOceanOpenWater && _featureFlags.EnableHeightContinentalMacro)
        {
            height -= CoastalMarginEvaluation.EvaluateTalusCarveMeters(
                _planet,
                coords.UnitDirection,
                macroShelfHeightMeters,
                height,
                seaLevel,
                basinContribution);
            height -= CoastalMarginEvaluation.EvaluateBeachRampCarveMeters(
                _planet,
                coords.UnitDirection,
                macroShelfHeightMeters,
                height,
                seaLevel,
                basinContribution);
        }

        if (_featureFlags.HasAnyOceanBathymetry
            && TerrainHeightEvaluation.IsOpenOceanCandidate(macroShelfHeightMeters, seaLevel, basinContribution))
        {
            double subSeaDepth = seaLevel - height;
            height -= TerrainHeightEvaluation.EvaluateOceanBathymetryMeters(
                _planet,
                coords.UnitDirection,
                subSeaDepth,
                macroShelfHeightMeters,
                seaLevel);
        }

        return new SurfaceSampleHeightStageResult(
            height,
            macroShelfHeightMeters,
            evaluation,
            featureMountains,
            basinContribution);
    }

    /// <summary>
    /// Stage 3 — Derives water state, then climate on top of it. Temperature and moisture
    /// use climate elevation (water surface when submerged, land height otherwise).
    /// Liquid kind/phase gates moisture and may zero frozen depth on cryogenic worlds.
    /// </summary>
    private SurfaceSampleHydrologyClimateStageResult EvaluateHydrologyAndClimate(
        SurfaceSampleHeightStageResult height,
        SurfaceSampleCoordinates coords,
        bool includeInlandHydrology = true)
    {
        if (!_featureFlags.EnableClimateHydrology)
            return CreateDryLandHydrologyClimateFallback(height);

        var hydroEquivalentRadius = 0d;
        SurfaceWaterClassification water;
        if (_featureFlags.EnableInlandHydrologyLakes && includeInlandHydrology)
        {
            var inland = _inlandHydrology.Sample(coords.SampleRequest, height.HeightMeters);
            if (inland.HasStandingLake)
            {
                water = new SurfaceWaterClassification(
                    inland.Cell.WaterLevelMeters,
                    inland.WaterDepthMeters,
                    SurfaceWaterBodyKind.Lake,
                    height.HeightMeters < _planet.Terrain.Profile.SeaLevelMeters,
                    inland.WaterBodyId);
                hydroEquivalentRadius = inland.Cell.EquivalentMajorRadiusMeters;
            }
            else
            {
                water = SurfaceWaterClassifier.Classify(
                    _planet,
                    height.HeightMeters,
                    height.MacroShelfHeightMeters,
                    height.BasinContribution);
            }
        }
        else
        {
            water = SurfaceWaterClassifier.Classify(
                _planet,
                height.HeightMeters,
                height.MacroShelfHeightMeters,
                height.BasinContribution);
        }

        double climateElevationMeters = water.WaterDepthMeters > 0d
            ? water.WaterLevelMeters
            : height.HeightMeters;

        // Latitude, elevation, and regional noise → temperature °C and band.
        TemperatureEvaluation temperature = _temperatureEvaluator
            .Evaluate(new TemperatureSampleRequest(
                coords.UnitDirection,
                climateElevationMeters,
                _planet.RadiusMeters,
                _planet.GenerationProfile,
                _planet.Terrain.Seed,
                PlanetTemperatureTuning.ForPlanetType(_planet.PlanetType)))
            .WithClassifiedBand(_planet.ResolvedClimateEnvelope);

        var seaLevelMeters = _planet.Terrain.Profile.SeaLevelMeters;
        var regionalTemperatureC = TemperatureElevationLapse.ResolveRegionalTemperatureC(
            temperature.TemperatureC,
            temperature.ElevationModifier,
            seaLevelMeters,
            _planet.GenerationProfile.Temperature.ElevationCoolingStrength);
        var regionalTemperatureBand = TemperatureBandClassifier.Classify(
            regionalTemperatureC,
            _planet.ResolvedClimateEnvelope);

        // Pick liquid type (fresh water, ice, lava, methane, etc.) from water state and temperature.
        SurfaceLiquidKind liquidKind = SurfaceLiquidResolver.Resolve(
            _planet,
            water,
            height.BasinContribution.DominantBasin,
            temperature.TemperatureC,
            temperature.Band);

        // Resolve whether that liquid is molten, frozen, or liquid at this temperature.
        SurfaceLiquidPhase liquidPhase = SurfaceLiquidResolver.ResolvePhase(
            liquidKind,
            temperature.TemperatureC,
            temperature.Band);

        SurfaceLiquidState liquid = new(liquidKind, liquidPhase);

        SurfaceWaterClassification adjustedWater = water with
        {
            WaterDepthMeters = ApplyFrozenWaterDepthZeroing(
                water.WaterDepthMeters,
                liquid.Kind,
                liquid.Phase,
                height.BasinContribution.BasinBedSmoothing,
                water.WaterBodyKind),
        };

        var moistureZone = MoistureZoneMapSampler.Sample(_planet, coords.UnitDirection);

        // Rainfall noise, basins, evaporation, and water body → moisture score and band.
        MoistureEvaluation moisture = _moistureEvaluator.Evaluate(new MoistureSampleRequest(
            coords.UnitDirection,
            climateElevationMeters,
            adjustedWater.WaterLevelMeters,
            adjustedWater.WaterDepthMeters,
            height.BasinContribution.DominantBasinStrength,
            height.Evaluation.BasinMask,
            adjustedWater.WaterBodyKind,
            liquid.Kind,
            temperature.TemperatureC,
            temperature.Band,
            _planet.RadiusMeters,
            _planet.GenerationProfile,
            _planet.Terrain.Seed,
            moistureZone.MacroMoisture01,
            moistureZone.Rainfall01,
            moistureZone.Evaporation01));

        return new SurfaceSampleHydrologyClimateStageResult(
            adjustedWater,
            climateElevationMeters,
            temperature,
            regionalTemperatureC,
            regionalTemperatureBand,
            liquid,
            moisture,
            hydroEquivalentRadius);
    }

    /// <summary>
    /// Stage 4 — Turns height + climate into gameplay-facing labels: slope, landform, biome,
    /// material, and blend weights. Landform is scored first; biome consumes landform context.
    /// </summary>
    private SurfaceSampleClassificationStageResult ClassifySurface(
        SurfaceSampleHeightStageResult height,
        SurfaceSampleHydrologyClimateStageResult climate,
        SurfaceSampleCoordinates coords,
        double slopeMeters)
    {
        if (!_featureFlags.EnableSurfaceLandformBiomes)
        {
            return CreateLandformBiomeFallbackWithCoastal(
                height,
                climate,
                slopeMeters,
                EvaluateCoastalMap(
                    coords,
                    height,
                    climate.Water,
                    height.BasinContribution));
        }

        PlanetTerrainProfile profile = _planet.Terrain.Profile;
        BasinHeightContributionResult basinContribution = height.BasinContribution;
        TerrainNoiseLayerEvaluation evaluation = height.Evaluation;
        FeatureMountainContribution featureMountains = height.FeatureMountains;
        SurfaceWaterClassification water = climate.Water;
        SurfaceLiquidState liquid = climate.Liquid;
        TemperatureEvaluation temperature = climate.Temperature;
        MoistureEvaluation moisture = climate.Moisture;

        double slope = water.WaterDepthMeters > TerrainTuning.DeepWaterDepthMeters
            ? 0d
            : slopeMeters;

        // Map height relative to sea level into [0, 1] for biome scoring.
        double relativeElevation = LandformCalibrationScorer.ComputeRelativeElevation(
            height.HeightMeters,
            profile.SeaLevelMeters,
            profile.ContinentalAmplitudeMeters);
        double normalizedElevation = Math.Clamp(relativeElevation, 0d, 1d);

        bool isBasin = basinContribution.InDepression && basinContribution.DominantBasinStrength > 0.2d;

        CoastalMapEvaluation coastal = EvaluateCoastalMap(
            coords,
            height,
            water,
            basinContribution);

        SurfaceLandformBlendWeights landformBlendWeights = SurfaceLandformClassifier.ComputeBlendWeights(
            profile,
            evaluation,
            _biomeThresholds,
            normalizedElevation,
            relativeElevation,
            featureMountains.UpliftMask,
            water.WaterDepthMeters,
            coastal.Realm,
            basinContribution.BasinBedSmoothing);

        SurfaceLandform landform = SurfaceLandformClassifier.Classify(
            profile,
            evaluation,
            normalizedElevation,
            relativeElevation,
            water,
            liquid.Kind,
            coastal.Realm,
            basinContribution.BasinBedSmoothing,
            featureMountains.UpliftMask,
            _biomeThresholds,
            _featureFlags.EnableOceanLandform);

        SurfaceBiomeClassificationRequest classificationRequest = CreateBiomeClassificationRequest(
            coords,
            height.HeightMeters,
            normalizedElevation,
            slope,
            water,
            isBasin,
            basinContribution.DominantBasinStrength,
            temperature,
            climate.RegionalTemperatureC,
            climate.RegionalTemperatureBand,
            moisture,
            liquid,
            coastal.Realm);

        // Score biomes from climate, water, slope, and landform — pick the winner.
        SurfaceBiome biome = SurfaceBiomeClassifier.Classify(classificationRequest, landform);

        // Dominant biome drives climate blend weights (Rule 12 v2).
        SurfaceClimateBiomeAffinities climateBiomeAffinities = SurfaceClimateBiomeAffinities.ForDominantBiome(biome);

        // Map landform + biome + liquid state to a renderable ground material.
        SurfaceMaterial material = SurfaceMaterialResolver.Resolve(_planet, landform, biome, liquid.Kind, liquid.Phase);

        // Merge noise and climate breakdowns into debug overlay values.
        SurfaceDebugValues debug = EnrichDebugValues(
            evaluation,
            featureMountains.Meters,
            profile.MountainAmplitudeMeters,
            temperature,
            moisture);

        return new SurfaceSampleClassificationStageResult(
            slope,
            normalizedElevation,
            isBasin,
            coastal.Realm,
            coastal.Band,
            landform,
            landformBlendWeights,
            biome,
            climateBiomeAffinities,
            material,
            debug);
    }

    private CoastalMapEvaluation EvaluateCoastalMap(
        SurfaceSampleCoordinates coords,
        SurfaceSampleHeightStageResult height,
        SurfaceWaterClassification water,
        BasinHeightContributionResult basinContribution)
    {
        if (!_featureFlags.EnableOceanOpenWater)
            return new CoastalMapEvaluation(CoastalRealm.Inland, CoastalBand.None);

        if (!_planet.ResolvedCoastalBandMap.IsEmpty)
        {
            var mapped = _planet.ResolvedCoastalBandMap.Sample(coords.SampleRequest.Address);
            if (basinContribution.InRim && !basinContribution.InDepression)
                return ApplyInlandBasinOverride(height, water, basinContribution);

            if (basinContribution.InDepression && water.WaterDepthMeters <= TerrainTuning.DeepWaterDepthMeters)
                return ApplyInlandBasinOverride(height, water, basinContribution);

            return mapped;
        }

        return _coastalEvaluator.Evaluate(CreateCoastalMapSampleRequest(height, water, basinContribution));
    }

    private CoastalMapEvaluation ApplyInlandBasinOverride(
        SurfaceSampleHeightStageResult height,
        SurfaceWaterClassification water,
        BasinHeightContributionResult basinContribution)
    {
        var request = CreateCoastalMapSampleRequest(height, water, basinContribution);
        var inlandBand = CoastalBandClassifier.Classify(CoastalRealm.Inland, request);
        return new CoastalMapEvaluation(
            CoastalRealm.Inland,
            inlandBand,
            CoastalBandClassifier.MapSeaBiome(inlandBand));
    }

    private CoastalMapSampleRequest CreateCoastalMapSampleRequest(
        SurfaceSampleHeightStageResult height,
        SurfaceWaterClassification water,
        BasinHeightContributionResult basinContribution) =>
        new(
            height.HeightMeters,
            _planet.Terrain.Profile.SeaLevelMeters,
            height.MacroShelfHeightMeters,
            water.WaterDepthMeters,
            water.WaterBodyKind,
            _featureFlags.EnableOceanOpenWater,
            basinContribution.InDepression,
            basinContribution.InRim && !basinContribution.InDepression);

    private SurfaceSampleClassificationStageResult CreateLandformBiomeFallbackWithCoastal(
        SurfaceSampleHeightStageResult height,
        SurfaceSampleHydrologyClimateStageResult climate,
        double slopeMeters,
        CoastalMapEvaluation coastal)
    {
        var result = CreateLandformBiomeFallback(height, climate, slopeMeters);
        return result with
        {
            CoastalRealm = coastal.Realm,
            CoastalBand = coastal.Band,
        };
    }

    /// <summary>
    /// Stage 5 — Flattens the three stage results into the public <see cref="SurfaceSample"/> record.
    /// No new evaluation happens here; this is the output contract for consumers.
    /// </summary>
    private SurfaceSample AssembleSurfaceSample(
        SurfaceSampleHeightStageResult height,
        SurfaceSampleHydrologyClimateStageResult climate,
        SurfaceSampleClassificationStageResult classification,
        SurfaceSampleCoordinates coords)
    {
        SurfaceWaterClassification water = climate.Water;
        SurfaceClimateBiomeBlendWeights climateBiomeBlendWeights =
            SurfaceClimateBiomeBlendWeights.FromAffinities(classification.ClimateBiomeAffinities);

        var dominantBasin = height.BasinContribution.DominantBasin;
        var majorRadius = climate.HydroEquivalentMajorRadiusMeters > 0d
            ? climate.HydroEquivalentMajorRadiusMeters
            : dominantBasin?.MajorRadiusMeters ?? 0d;
        var waterbodyType = SurfaceWaterbodyClassifier.Classify(new SurfaceWaterbodyClassificationRequest(
            water.WaterBodyKind,
            dominantBasin?.Kind,
            majorRadius,
            climate.Liquid.Kind,
            classification.Biome,
            climate.Moisture.Band,
            climate.Moisture.Moisture,
            classification.Slope,
            water.WaterDepthMeters,
            _planet.GenerationProfile.Moisture.EvaporationStrength,
            _planet.Terrain.Profile));

        var seaLevel = _planet.Terrain.Profile.SeaLevelMeters;
        var isBeachCandidate = BeachCandidateEvaluator.Evaluate(
            classification.Slope,
            water.WaterDepthMeters,
            classification.Landform,
            classification.CoastalRealm,
            classification.CoastalBand);

        var hydrosphere = SurfaceHydrosphereMapper.Map(
            water.WaterBodyKind,
            waterbodyType,
            climate.Liquid.Kind,
            climate.Liquid.Phase,
            water.WaterDepthMeters,
            climate.Temperature.TemperatureC);

        var latitudeDegrees = Math.Asin(Math.Clamp(coords.UnitDirection.Y, -1d, 1d)) * (180d / Math.PI);
        var geologyProvince = MinimalGeologyProvinceScorer.Score(new MinimalGeologyProvinceRequest(
            _planet.PlanetSeed,
            coords.Local.LocalXMeters,
            coords.Local.LocalZMeters,
            latitudeDegrees,
            classification.IsBasin,
            classification.NormalizedElevation,
            climate.Moisture.Moisture,
            climate.Moisture.Band,
            classification.Biome,
            classification.Landform,
            hydrosphere,
            classification.Slope,
            _planet.GenerationProfile.Geology.MetalRichness,
            _planet.GenerationProfile.Chemistry.SaltRichness));

        var surfaceCoverProfile = SurfaceCoverProfileResolver.Resolve(new SurfaceCoverProfileRequest(
            _planet.PlanetSeed,
            coords.SampleRequest.Address.U,
            coords.SampleRequest.Address.V,
            classification.Landform,
            classification.Biome,
            climate.Moisture.Band,
            hydrosphere,
            climate.Temperature.Band));

        return new SurfaceSample(
            HeightMeters: height.HeightMeters,
            WaterLevelMeters: water.WaterLevelMeters,
            WaterDepthMeters: water.WaterDepthMeters,
            Slope: classification.Slope,
            Landform: classification.Landform,
            Biome: classification.Biome,
            Material: classification.Material,
            DebugValues: classification.DebugValues,
            LandformBlendWeights: classification.LandformBlendWeights,
            NormalizedElevation: classification.NormalizedElevation,
            BasinStrength: height.BasinContribution.DominantBasinStrength,
            IsBelowSeaLevel: water.IsBelowSeaLevel,
            IsBasin: classification.IsBasin,
            CoastalRealm: classification.CoastalRealm,
            CoastalBand: classification.CoastalBand,
            WaterBodyKind: water.WaterBodyKind,
            WaterbodyType: waterbodyType,
            LiquidKind: climate.Liquid.Kind,
            LiquidPhase: climate.Liquid.Phase,
            TemperatureC: climate.Temperature.TemperatureC,
            TemperatureBand: climate.Temperature.Band,
            RegionalTemperatureC: climate.RegionalTemperatureC,
            RegionalTemperatureBand: climate.RegionalTemperatureBand,
            Moisture: climate.Moisture.Moisture,
            WaterPresence: climate.Moisture.WaterPresence,
            MoistureBand: climate.Moisture.Band,
            ClimateBiomeAffinities: classification.ClimateBiomeAffinities,
            ClimateBiomeBlendWeights: climateBiomeBlendWeights,
            IsBeachCandidate: isBeachCandidate,
            Hydrosphere: hydrosphere,
            GeologyProvince: geologyProvince,
            SurfaceCoverProfile: surfaceCoverProfile,
            WaterBodyId: water.WaterBodyId);
    }

    private SurfaceSampleHydrologyClimateStageResult CreateDryLandHydrologyClimateFallback(
        SurfaceSampleHeightStageResult height)
    {
        var seaLevel = _planet.Terrain.Profile.SeaLevelMeters;
        var water = new SurfaceWaterClassification(
            seaLevel,
            0d,
            SurfaceWaterBodyKind.None,
            height.HeightMeters < seaLevel);
        var temperature = new TemperatureEvaluation(
            15d,
            0d,
            0d,
            0d,
            0d,
            TemperatureBand.Mild);
        var liquid = SurfaceLiquidState.None;
        var moisture = new MoistureEvaluation(
            Moisture: 0.5d,
            WaterPresence: 0d,
            Band: MoistureBand.Moderate,
            BaseMoisture: 0.5d,
            WaterBodyContribution: 0d,
            BasinContribution: 0d,
            RainfallContribution: 0d,
            EvaporationPenalty: 0d,
            TemperaturePenalty: 0d,
            IceCoverage: 0d);

        return new SurfaceSampleHydrologyClimateStageResult(
            water,
            height.HeightMeters,
            temperature,
            RegionalTemperatureC: temperature.TemperatureC,
            RegionalTemperatureBand: temperature.Band,
            liquid,
            moisture);
    }

    private SurfaceSampleClassificationStageResult CreateLandformBiomeFallback(
        SurfaceSampleHeightStageResult height,
        SurfaceSampleHydrologyClimateStageResult climate,
        double slopeMeters)
    {
        var profile = _planet.Terrain.Profile;
        var normalizedElevation = ComputeNormalizedElevation(
            height.HeightMeters,
            profile.SeaLevelMeters,
            profile.ContinentalAmplitudeMeters);
        var landform = SurfaceLandform.Plains;
        var biome = SurfaceBiome.Grassland;
        var material = SurfaceMaterial.Soil;
        var affinities = SurfaceClimateBiomeAffinities.ForDominantBiome(biome);
        var debug = EnrichDebugValues(
            height.Evaluation,
            height.FeatureMountains.Meters,
            profile.MountainAmplitudeMeters,
            climate.Temperature,
            climate.Moisture);

        return new SurfaceSampleClassificationStageResult(
            slopeMeters,
            normalizedElevation,
            false,
            CoastalRealm.Inland,
            CoastalBand.None,
            landform,
            SurfaceLandformBlendWeights.PlainsOnly,
            biome,
            affinities,
            material,
            debug);
    }

    private static double ApplyBasinToHeight(
        double height,
        BasinHeightContributionResult contribution,
        double proceduralBasinMeters)
    {
        BasinHeightContribution.ApplyToHeight(ref height, contribution, proceduralBasinMeters);
        return height;
    }

    private double ApplyFrozenWaterDepthZeroing(
        double waterDepthMeters,
        SurfaceLiquidKind liquidKind,
        SurfaceLiquidPhase liquidPhase,
        bool basinBedSmoothing,
        SurfaceWaterBodyKind waterBodyKind)
    {
        _ = basinBedSmoothing;
        _ = waterBodyKind;

        // Frozen water ice (temperate or cryogenic) is solid — no liquid mesh / swimmable depth.
        if (liquidKind == SurfaceLiquidKind.FrozenWaterIce
            || liquidPhase == SurfaceLiquidPhase.FrozenSolid)
            return 0d;

        return waterDepthMeters;
    }

    private SurfaceBiomeClassificationRequest CreateBiomeClassificationRequest(
        SurfaceSampleCoordinates coords,
        double heightMeters,
        double normalizedElevation,
        double slope,
        SurfaceWaterClassification water,
        bool isBasin,
        double basinStrength,
        TemperatureEvaluation temperature,
        double regionalTemperatureC,
        TemperatureBand regionalTemperatureBand,
        MoistureEvaluation moisture,
        SurfaceLiquidState liquid,
        CoastalRealm coastalRealm)
    {
        var mixCellHash = BiomeMixPicker.ComputeCellHash(
            _planet.PlanetSeed,
            coords.SampleRequest.Address);

        return new SurfaceBiomeClassificationRequest(
            _planet,
            heightMeters,
            normalizedElevation,
            slope,
            water.WaterDepthMeters,
            water.WaterBodyKind == SurfaceWaterBodyKind.Ocean && water.WaterDepthMeters > TerrainTuning.DeepWaterDepthMeters,
            water.WaterBodyKind == SurfaceWaterBodyKind.Lake && water.WaterDepthMeters > 0d,
            coastalRealm,
            isBasin,
            basinStrength,
            temperature.Band,
            temperature.TemperatureC,
            regionalTemperatureBand,
            regionalTemperatureC,
            moisture.Band,
            moisture.Moisture,
            moisture.WaterPresence,
            liquid.Kind,
            liquid.Phase,
            _planet.GenerationProfile.Geology.Volcanism,
            // Planet-type biology potential (e.g. forest suitability caps).
            SurfaceBiomeClassificationRequest.ResolveBiologyPotential(_planet),
            _planet.GenerationProfile.Chemistry.ToxicityPotential,
            _biomeThresholds.ForestAffinityThreshold,
            _biomeThresholds.WetlandMoistureThreshold,
            mixCellHash);
    }

    private static SurfaceDebugValues EnrichDebugValues(
        TerrainNoiseLayerEvaluation evaluation,
        double featureMountainMeters,
        double mountainAmplitudeMeters,
        TemperatureEvaluation temperature,
        MoistureEvaluation moisture)
    {
        return evaluation.DebugValues with
        {
            MountainRidge = evaluation.DebugValues.MountainRidge + (featureMountainMeters / Math.Max(mountainAmplitudeMeters, 1d)),
            TemperatureC = temperature.TemperatureC,
            TemperatureBand = temperature.Band,
            LatitudeTemperatureModifier = temperature.LatitudeModifier,
            ElevationTemperatureModifier = temperature.ElevationModifier,
            RegionalTemperatureModifier = temperature.RegionalNoiseModifier,
            VolcanicTemperatureModifier = temperature.VolcanicModifier,
            Moisture = moisture.Moisture,
            WaterPresence = moisture.WaterPresence,
            MoistureBand = moisture.Band,
            BasinMoistureContribution = moisture.BasinContribution,
            RainfallMoistureContribution = moisture.RainfallContribution,
            EvaporationMoisturePenalty = moisture.EvaporationPenalty,
            TemperatureMoisturePenalty = moisture.TemperaturePenalty,
            IceCoverage = moisture.IceCoverage,
        };
    }

    private static double ComputeNormalizedElevation(double heightMeters, double seaLevelMeters, double continentalAmplitudeMeters)
    {
        double referenceRange = Math.Max(2d * continentalAmplitudeMeters, 1d);
        return Math.Clamp((heightMeters - seaLevelMeters) / referenceRange, 0d, 1d);
    }

    private double EstimateSlope(Vector3D unitDirection)
    {
        double spacing = _planet.Terrain.Profile.NormalSampleSpacingMeters;
        // Finite-difference slope from four neighboring full-height samples.
        return TerrainSurfaceHeightSampler.EstimateLandSurfaceSlope(
            _planet,
            unitDirection,
            _mountainRanges,
            _basins,
            spacing);
    }
}

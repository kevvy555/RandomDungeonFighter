using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Chunks;
using MineIT.WorldGeneration.Terrain.Features.Basins;
using MineIT.WorldGeneration.Terrain.Features.Catalog;
using MineIT.WorldGeneration.Terrain.Features.Mountains;
using MineIT.WorldGeneration.Terrain.Features.Rifts;
using MineIT.WorldGeneration.Terrain.Features.Shared;
using MineIT.WorldGeneration.Maps.Moisture;
using MineIT.WorldGeneration.Maps.Temperature;
using MineIT.WorldGeneration.Terrain.Hydrology.Inland;



namespace MineIT.WorldGeneration.Terrain.Sampling;



/// <summary>

/// Runtime facade for planet surface sampling. Wires Stage 2a (elevation feature catalog)

/// and Stages 2b+3 (<see cref="SurfaceSamplePipeline"/>). See

/// <c>Documentation/design/Generation/CelestialBodyGeneration/PlanetSurfaceGenerationSystem.md</c>.

/// </summary>

public sealed class ProceduralSurfaceProvider : IPlanetSurfaceSampler

{

    public const int CurrentGeneratorVersion = Generation.GenerationVersion.Current;



    private const int DefaultGridParallelismDivisor = 4;



    private readonly PlanetDefinition _planet;

    private readonly IElevationFeatureCatalog _elevationCatalog;

    private readonly SurfaceBiomeCalibratedThresholds _biomeThresholds;

    private readonly IInlandHydrologyProvider _inlandHydrology;

    private readonly SurfaceSamplePipeline _pipeline;



    public ProceduralSurfaceProvider(PlanetDefinition planet)

    {

        _planet = planet;

        _elevationCatalog = ReferenceEquals(planet.ElevationCatalog, ElevationFeatureCatalogs.Empty)
            ? ElevationFeatureCatalogBuilder.Build(planet)
            : planet.ElevationCatalog;

        _biomeThresholds = ResolveBiomeThresholds(planet);

        _inlandHydrology = CreateInlandHydrology(_elevationCatalog.Mountains);
        _pipeline = CreatePipeline(_elevationCatalog.Mountains, _elevationCatalog.Rifts, _elevationCatalog.Basins);

    }



    /// <summary>

    /// Test/diagnostic constructor: inject pre-built Stage 2a providers.

    /// </summary>

    public ProceduralSurfaceProvider(

        PlanetDefinition planet,

        IMountainRangeFeatureProvider mountainRanges,

        IRiftValleyFeatureProvider riftValleys,

        IBasinFeatureProvider basins)

    {

        _planet = planet;

        _elevationCatalog = new InjectedElevationFeatureCatalog(mountainRanges, riftValleys, basins);

        _biomeThresholds = ResolveBiomeThresholds(planet);

        _inlandHydrology = CreateInlandHydrology(mountainRanges);
        _pipeline = CreatePipeline(mountainRanges, riftValleys, basins);

    }

    private IInlandHydrologyProvider CreateInlandHydrology(IMountainRangeFeatureProvider mountainRanges) =>
        _planet.ResolvedFeatureFlags.EnableInlandHydrologyLakes
            ? new RegionalInlandHydrologyProvider(_planet, mountainRanges)
            : EmptyInlandHydrologyProvider.Instance;

    private SurfaceSamplePipeline CreatePipeline(

        IMountainRangeFeatureProvider mountainRanges,

        IRiftValleyFeatureProvider riftValleys,

        IBasinFeatureProvider basins) =>
        new(

            _planet,

            mountainRanges,

            riftValleys,

            basins,

            _inlandHydrology,

            _biomeThresholds,

            new TemperatureMapEvaluator(),

            new MoistureMapEvaluator());


    private static SurfaceBiomeCalibratedThresholds ResolveBiomeThresholds(PlanetDefinition planet)
    {
        if (planet.CalibratedBiomeThresholds is { } calibrated)
            return calibrated;

        var defaults = SurfaceBiomeCalibratedThresholds.FromProfileDefaults(planet.Terrain.Profile);
        return defaults with
        {
            ForestAffinityThreshold = ArchetypeBiomeParameters.ResolveForestAffinityThreshold(planet),
            WetlandMoistureThreshold = ArchetypeBiomeParameters.ResolveWetlandMoistureThreshold(planet),
        };
    }



    public PlanetDefinition Planet => _planet;



    public IBasinFeatureProvider BasinFeatureProvider => _elevationCatalog.Basins;



    public IMountainRangeFeatureProvider MountainRangeFeatureProvider => _elevationCatalog.Mountains;



    public SurfaceBiomeCalibratedThresholds BiomeThresholds => _biomeThresholds;



    public SurfaceSample Sample(SurfaceSampleRequest request)

    {

        if (!string.Equals(request.PlanetId, _planet.PlanetId, StringComparison.Ordinal))

            throw new ArgumentException($"Request planet '{request.PlanetId}' does not match provider planet '{_planet.PlanetId}'.", nameof(request));



        return SampleAt(request.Address, request.IncludeSlope, request.IncludeInlandHydrology);

    }



    // RDF lab adapter: height is independent of the later hydrology/climate/classification stages.
    public double SampleHeight(SurfaceSampleRequest request)
    {
        if(!string.Equals(request.PlanetId,_planet.PlanetId,StringComparison.Ordinal))
            throw new ArgumentException("Wrong planet.",nameof(request));
        return _pipeline.SampleHeight(request.Address);
    }

    private SurfaceSample SampleAt(
        CubeSphereSurfaceAddress address,
        bool includeSlope,
        bool includeInlandHydrology = true) =>
        _pipeline.Sample(address, includeSlope, includeInlandHydrology);



    public void SampleGrid(

        SurfaceGridSampleRequest request,

        SurfaceSample[] output,

        SurfaceGridSampleOptions options = default)

    {

        ValidateGridRequest(request, output);

        if (!options.SkipFeatureRegionWarm)

            WarmFeatureRegionsForGrid(request);



        int parallelism = ResolveGridParallelism(options.MaxParallelism);
        bool bakeSlope = options.BakeSlope && options.SpacingMeters > 0d;
        SurfaceGridCellSampleStages[]? stages = bakeSlope ? new SurfaceGridCellSampleStages[output.Length] : null;

        if (parallelism <= 1)
        {
            SampleGridSerial(request, output, options, stages);
        }
        else
        {
            Parallel.For(
                0,
                output.Length,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = parallelism,
                    CancellationToken = options.CancellationToken,
                },
                index =>
                {
                    int x = index % request.Width;
                    int z = index / request.Width;
                    FillGridCell(request, x, z, index, output, stages, bakeSlope);
                });
        }

        if (bakeSlope)
        {
            ChunkSlopeBaker.Bake(output, request.Width, request.Height, options.SpacingMeters);
            for (var index = 0; index < output.Length; index++)
                output[index] = _pipeline.AssembleFromStages(stages![index], output[index].Slope);
        }
    }



    private static void ValidateGridRequest(SurfaceGridSampleRequest request, SurfaceSample[] output)

    {

        if (request.Width < 1 || request.Height < 1)

            throw new ArgumentOutOfRangeException(nameof(request), "Grid width and height must be at least 1.");



        var expectedLength = checked(request.Width * request.Height);

        if (output.Length != expectedLength)

            throw new ArgumentException($"Output array length {output.Length} does not match grid size {expectedLength}.", nameof(output));

    }



    private void SampleGridSerial(
        SurfaceGridSampleRequest request,
        SurfaceSample[] output,
        SurfaceGridSampleOptions options,
        SurfaceGridCellSampleStages[]? stages)
    {
        int index = 0;
        for (int z = 0; z < request.Height; z++)
        {
            options.CancellationToken.ThrowIfCancellationRequested();
            for (int x = 0; x < request.Width; x++)
            {
                FillGridCell(request, x, z, index, output, stages, stages is not null);
                index++;
            }
        }
    }

    private void FillGridCell(
        SurfaceGridSampleRequest request,
        int gridX,
        int gridZ,
        int index,
        SurfaceSample[] output,
        SurfaceGridCellSampleStages[]? stages,
        bool bakeSlope)
    {
        CubeSphereSurfaceAddress address = GridCellAddress(request, gridX, gridZ);
        if (bakeSlope)
        {
            var cellStages = _pipeline.SampleGridCellStages(address, request.IncludeInlandHydrology);
            stages![index] = cellStages;
            output[index] = _pipeline.AssembleFromStages(cellStages, slopeMeters: 0d);
            return;
        }

        output[index] = SampleAt(address, request.IncludeSlope, request.IncludeInlandHydrology);
    }



    private static CubeSphereSurfaceAddress GridCellAddress(SurfaceGridSampleRequest request, int gridX, int gridZ)

    {

        var u = request.OriginU + (gridX * request.StepU);

        var v = request.OriginV + (gridZ * request.StepV);

        return new CubeSphereSurfaceAddress(request.FaceId, u, v, 0d);

    }



    private void WarmFeatureRegionsForGrid(SurfaceGridSampleRequest request)

    {

        if (!string.Equals(request.PlanetId, _planet.PlanetId, StringComparison.Ordinal))

            throw new ArgumentException($"Request planet '{request.PlanetId}' does not match provider planet '{_planet.PlanetId}'.", nameof(request));



        var corners = new[]

        {

            SurfaceFeatureLocalCoordinatesConverter.FromAddress(GridCellAddress(request, 0, 0), _planet.RadiusMeters),

            SurfaceFeatureLocalCoordinatesConverter.FromAddress(GridCellAddress(request, request.Width - 1, 0), _planet.RadiusMeters),

            SurfaceFeatureLocalCoordinatesConverter.FromAddress(GridCellAddress(request, 0, request.Height - 1), _planet.RadiusMeters),

            SurfaceFeatureLocalCoordinatesConverter.FromAddress(GridCellAddress(request, request.Width - 1, request.Height - 1), _planet.RadiusMeters),

        };



        var minLocalX = corners.Min(point => point.LocalXMeters);

        var maxLocalX = corners.Max(point => point.LocalXMeters);

        var minLocalZ = corners.Min(point => point.LocalZMeters);

        var maxLocalZ = corners.Max(point => point.LocalZMeters);



        _elevationCatalog.WarmRegionsForLocalBounds(

            request.FaceId,

            minLocalX,

            maxLocalX,

            minLocalZ,

            maxLocalZ);

        if (request.IncludeInlandHydrology)
        {
            _inlandHydrology.WarmRegionsForLocalBounds(
                request.FaceId,
                minLocalX,
                maxLocalX,
                minLocalZ,
                maxLocalZ);
        }

    }



    private static int ResolveGridParallelism(int requestedMaxParallelism) =>

        requestedMaxParallelism > 0

            ? requestedMaxParallelism

            : Math.Max(1, Environment.ProcessorCount / DefaultGridParallelismDivisor);



    private sealed class InjectedElevationFeatureCatalog : IElevationFeatureCatalog

    {

        public InjectedElevationFeatureCatalog(

            IMountainRangeFeatureProvider mountains,

            IRiftValleyFeatureProvider rifts,

            IBasinFeatureProvider basins)

        {

            Mountains = mountains;

            Rifts = rifts;

            Basins = basins;

        }



        public IMountainRangeFeatureProvider Mountains { get; }



        public IRiftValleyFeatureProvider Rifts { get; }



        public IBasinFeatureProvider Basins { get; }



        public void WarmRegionsForLocalBounds(

            CubeSphereFaceId face,

            double minLocalXMeters,

            double maxLocalXMeters,

            double minLocalZMeters,

            double maxLocalZMeters)

        {

            if (Mountains is DeterministicMountainRangeFeatureProvider deterministicMountains)

            {

                deterministicMountains.WarmRegionsForLocalBounds(

                    face,

                    minLocalXMeters,

                    maxLocalXMeters,

                    minLocalZMeters,

                    maxLocalZMeters);

            }



            if (Basins is DeterministicBasinFeatureProvider deterministicBasins)

            {

                deterministicBasins.WarmRegionsForLocalBounds(

                    face,

                    minLocalXMeters,

                    maxLocalXMeters,

                    minLocalZMeters,

                    maxLocalZMeters);

            }

        }

    }

}


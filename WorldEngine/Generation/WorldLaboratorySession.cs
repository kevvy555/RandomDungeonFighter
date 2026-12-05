using MineIT.Content.Json;
using MineIT.SubstanceSystem.Content;
using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Universe;
using MineIT.WorldGeneration.SolarSystem;
using MineIT.WorldGeneration.Planet.Create;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Sampling;
using WorldEngine.Terrain;
using WorldEngine.Spatial;

namespace WorldEngine.Generation;

/// <summary>Isolated laboratory session using the original imported MineIT generator, not RDF gameplay state.</summary>
public sealed class WorldLaboratorySession
{
    public ProceduralWorldCreateResult World { get; }
    public IPlanetSurfaceSampler Surface { get; }
    public TerrainEdits Edits { get; }
    public PlanetDensityField Density { get; }
    public int Seed { get; }
    public ReferenceFrameRegistry Frames { get; }
    public DensityTileCache DensityTiles { get; }=new();

    private WorldLaboratorySession(int seed,ProceduralWorldCreateResult world)
    {
        Seed=seed; World=world;
        Surface=PlanetSurfaceFactory.CreateSampler(world.Planet);
        Edits=new(world.Planet.PlanetId);
        Density=new(world.Planet,Surface);
        Frames=PlanetaryFrameFactory.Create(world.HomeSystem,world.ActivePlanetHeader,world.Planet.PlanetId);
    }

    public static WorldLaboratorySession Create(int seed,string generationRoot,double? radiusOverride=null,bool showcase=true,string? tuningRoot=null)
    {
        var load=new JsonGenerationContentSource().Load(new GenerationContentLoadOptions(generationRoot));
        var errors=load.Issues.Where(x=>x.Severity==GenerationContentValidationSeverity.Error).ToArray();
        if(errors.Length>0) throw new InvalidDataException(string.Join(Environment.NewLine,errors.Select(x=>x.Message)));
        if(radiusOverride is double radius && (!double.IsFinite(radius)||radius<=0))
            throw new ArgumentOutOfRangeException(nameof(radiusOverride));
        var tuning=GenerationTuningLoader.Load(tuningRoot??Path.Combine(
            Path.GetDirectoryName(Path.GetFullPath(generationRoot).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar))!,
            "GameTuning"));
        var world=showcase ? PlanetTypeShowcaseWorldFactory.Create(seed,load.Catalog,tuning,
            landingRadiusMetersOverride:radiusOverride) : CreateGenerated(seed,load.Catalog,radiusOverride,tuning);
        return new(seed,world);
    }

    private static ProceduralWorldCreateResult CreateGenerated(int seed,GenerationContentCatalog catalog,double? radius,PlanetCreateTuning tuning)
    {
        var universe=UniverseGenerator.Create(seed,catalog,tuning:tuning.Universe);
        var home=PlayerHomeSystemSelector.Select(universe,catalog,tuning.Galaxy);
        var system=home.StarSystem;
        var rocky=system.Planets.Where(p=>p.BodyKind.Equals("RockyPlanet",StringComparison.OrdinalIgnoreCase)).ToArray();
        var header=rocky.FirstOrDefault(p=>p.OrbitZone.Equals("Habitable",StringComparison.OrdinalIgnoreCase))
            ??rocky.FirstOrDefault()??throw new InvalidOperationException("Generated system has no rocky planet; try another seed or showcase.");
        var metres=radius??header.RadiusKm*1000;
        header=header with {RadiusKm=metres/1000};
        var context=PlanetCreateContextBuilder.BuildFromExistingWorld(header,system,home.Home.Galaxy,universe,catalog,tuning,metres);
        return new(universe,home.Home.Galaxy,system,header,PlanetCreatePipeline.Create(context));
    }
}

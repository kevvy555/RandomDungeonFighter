using MineIT.Content.Json;
using MineIT.SubstanceSystem;
using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Universe;
using MineIT.WorldGeneration.SolarSystem;
using MineIT.WorldGeneration.Planet.Create;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Sampling;
using WorldEngine.Terrain;
using WorldEngine.Geology;
using WorldEngine.Spatial;
using MineIT.WorldGeneration.Planet.Types;
using MineIT.WorldGeneration.Coordinates.CubeSphere;

namespace WorldEngine.Generation;

/// <summary>Isolated laboratory session using the original imported MineIT generator, not RDF gameplay state.</summary>
public sealed class WorldLaboratorySession
{
    public ProceduralWorldCreateResult World { get; }
    public IPlanetSurfaceSampler Surface { get; }
    public TerrainEdits Edits { get; }
    public PlanetDensityField Density { get; }
    public PlanetGeologySampler Geology { get; }
    public int Seed { get; }
    public ReferenceFrameRegistry Frames { get; }
    public GenerationContentCatalog GenerationCatalog { get; }
    public PlanetCreateTuning Tuning { get; }
    public ISubstanceSystem Substances { get; }
    public DensityTileCache DensityTiles { get; }=new();
    public DensityChunkMeshCache MeshTiles {get;}=new();
    public BodyVolumeMeshCache BodyMeshes {get;}=new();
    public LabPlanetLedger Ledger {get;}
    public IReadOnlyList<PlanetHeaderRecord> Destinations=>Ledger.Headers;

    private WorldLaboratorySession(int seed,ProceduralWorldCreateResult world,GenerationContentCatalog catalog,
        PlanetCreateTuning tuning,ISubstanceSystem substances,LabPlanetLedger? ledger=null,ReferenceFrameRegistry? frames=null)
    {
        Seed=seed; World=world;GenerationCatalog=catalog;Tuning=tuning;Substances=substances;
        Surface=PlanetSurfaceFactory.CreateSampler(world.Planet);
        Ledger=ledger??new LabPlanetLedger(world.HomeSystem.Planets,world.ActivePlanetHeader);
        Edits=Ledger.EditsFor(world.Planet.PlanetId);
        Density=new(world.Planet,Surface);
        Geology=new(world.Planet,Surface);
        Frames=frames??PlanetaryFrameFactory.Create(world.HomeSystem,world.ActivePlanetHeader,world.Planet.PlanetId);
    }

    public static WorldLaboratorySession Create(int seed,string generationRoot,double? radiusOverride=null,bool showcase=true,string? tuningRoot=null)
    {
        var load=new JsonGenerationContentSource().Load(new GenerationContentLoadOptions(generationRoot));
        var errors=load.Issues.Where(x=>x.Severity==GenerationContentValidationSeverity.Error).ToArray();
        if(errors.Length>0) throw new InvalidDataException(string.Join(Environment.NewLine,errors.Select(x=>x.Message)));
        if(radiusOverride is double radius && (!double.IsFinite(radius)||radius<=0))
            throw new ArgumentOutOfRangeException(nameof(radiusOverride));
        var root=Path.GetDirectoryName(Path.GetFullPath(generationRoot).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar))
            ??throw new ArgumentException("Generation root must have a parent.");
        tuningRoot??=Path.Combine(root,"GameTuning");
        var tuning=GenerationTuningLoader.Load(tuningRoot);
        var substances=LabSubstanceLoader.Load(Path.Combine(root,"GameContent"),tuningRoot);
        var world=showcase ? PlanetTypeShowcaseWorldFactory.Create(seed,load.Catalog,tuning,
            landingRadiusMetersOverride:radiusOverride) : CreateGenerated(seed,load.Catalog,radiusOverride,tuning);
        return new(seed,world,load.Catalog,tuning,substances);
    }

    public WorldLaboratorySession Visit(string planetId)
    {
        var header=Ledger.Header(planetId);
        if(planetId==World.Planet.PlanetId)return this;
        var metres=header.RadiusKm*1000;
        var context=PlanetTypeShowcaseIds.IsShowcaseSystem(World.HomeSystem)&&
            PlanetTypeShowcaseIds.TryResolvePlanetType(planetId,out var type)
            ?PlanetTypeShowcasePresets.BuildCreateContext(header,World.HomeSystem,World.HomeGalaxy,
                World.Universe,GenerationCatalog,Tuning,type,metres,header.DisplayName)
            :PlanetCreateContextBuilder.BuildFromExistingWorld(header,World.HomeSystem,World.HomeGalaxy,
                World.Universe,GenerationCatalog,Tuning,metres);
        var world=new ProceduralWorldCreateResult(World.Universe,World.HomeGalaxy,World.HomeSystem,header,
            PlanetCreatePipeline.Create(context));
        return new(Seed,world,GenerationCatalog,Tuning,Substances,Ledger,Frames);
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

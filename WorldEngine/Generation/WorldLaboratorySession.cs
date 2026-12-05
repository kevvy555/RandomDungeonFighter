using MineIT.Content.Json;
using MineIT.SubstanceSystem.Content;
using MineIT.WorldGeneration.Content;
using MineIT.WorldGeneration.Planet.Create;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Terrain.Sampling;
using WorldEngine.Terrain;

namespace WorldEngine.Generation;

/// <summary>Isolated laboratory session using the original imported MineIT generator, not RDF gameplay state.</summary>
public sealed class WorldLaboratorySession
{
    public ProceduralWorldCreateResult World { get; }
    public IPlanetSurfaceSampler Surface { get; }
    public TerrainEdits Edits { get; }
    public PlanetDensityField Density { get; }
    public int Seed { get; }

    private WorldLaboratorySession(int seed,ProceduralWorldCreateResult world)
    {
        Seed=seed; World=world;
        Surface=PlanetSurfaceFactory.CreateSampler(world.Planet);
        Edits=new(world.Planet.PlanetId);
        Density=new(world.Planet,Surface);
    }

    public static WorldLaboratorySession Create(int seed,string generationRoot,double? radiusOverride=null)
    {
        var load=new JsonGenerationContentSource().Load(new GenerationContentLoadOptions(generationRoot));
        var errors=load.Issues.Where(x=>x.Severity==GenerationContentValidationSeverity.Error).ToArray();
        if(errors.Length>0) throw new InvalidDataException(string.Join(Environment.NewLine,errors.Select(x=>x.Message)));
        if(radiusOverride is double radius && (!double.IsFinite(radius)||radius<=0))
            throw new ArgumentOutOfRangeException(nameof(radiusOverride));
        var world=PlanetTypeShowcaseWorldFactory.Create(seed,load.Catalog,PlanetCreateTuning.Default,
            landingRadiusMetersOverride:radiusOverride);
        return new(seed,world);
    }
}

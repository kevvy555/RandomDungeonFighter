using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Loads the existing authoritative definitions and packaged species/injury data.</summary>
public sealed class GameDataCatalog
{
    public GameDataCatalog(GameDefinitionsStorage storage, GameDefinitionsDocument document,
        StubPartDefinitionService parts, SpeciesDefinitionStore species,
        SpeciesDefinitionService speciesDefinitions, InjuryEffectDefinitionService injuries)
    {
        Storage = storage;
        Document = document;
        Parts = parts;
        Definitions = new GameDefinitionStore(document, parts, physicalCatalogue:true);
        Species = species;
        SpeciesDefinitions = speciesDefinitions;
        InjuryDefinitions = injuries;
    }

    public GameDefinitionsStorage Storage { get; }
    public GameDefinitionsDocument Document { get; }
    public StubPartDefinitionService Parts { get; }
    public IDefinitionStore Definitions { get; }
    public SpeciesDefinitionStore Species { get; }
    public ISpeciesDefinitionService SpeciesDefinitions { get; }
    public IInjuryEffectDefinitionService InjuryDefinitions { get; }

    public static GameDataCatalog Open(string appDataPath, string packagedDataPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appDataPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(packagedDataPath);
        var speciesPath = Path.Combine(packagedDataPath, "species");
        var injuryPath = Path.Combine(packagedDataPath, "InjuryEffects");
        PackagedGameResources.RequireDefinitions(packagedDataPath);

        var species = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(species);
        var speciesDefinitions = new SpeciesDefinitionService(species, speciesPath);
        var injuries = new InjuryEffectDefinitionService(injuryPath);
        if (injuries.GetDefinition("generic") is null)
            throw new InvalidDataException("Missing generic injury definition.");

        var definitionsPath = Path.Combine(appDataPath, "definitions.json");
        var definitionsStorage = new GameDefinitionsStorage(definitionsPath);
        var seed = GameDataSeeder.CreateSeedDocument();
        var existing = File.Exists(definitionsPath);
        var document = existing ? definitionsStorage.Load(requireValidDocument:true) : seed;
        if (existing)
            AddMissingDefinitions(document, seed);
        else
            definitionsStorage.Save(document);

        ValidateDefinitions(document);
        var partPath = Path.Combine(appDataPath, "part-library.json");
        var bundledPartPath = PartLibraryStorage.GetDefaultPath();
        if (!File.Exists(partPath) && File.Exists(bundledPartPath) &&
            !Path.GetFullPath(partPath).Equals(Path.GetFullPath(bundledPartPath), StringComparison.OrdinalIgnoreCase))
            File.Copy(bundledPartPath, partPath, overwrite: false);

        var parts = new StubPartDefinitionService(new PartLibraryStorage(partPath), preserveAuthoredLibrary: true);
        return new GameDataCatalog(definitionsStorage, document, parts, species, speciesDefinitions, injuries);
    }

    /// <summary>Add only new seed IDs; preserve user-defined values and existing definitions.</summary>
    public static void AddMissingDefinitions(GameDefinitionsDocument document, GameDefinitionsDocument seed)
    {
        AddMissing(document.Materials, seed.Materials, item => item.Id);
        AddMissing(document.Recipes, seed.Recipes, item => item.Id);
        AddMissing(document.Stations, seed.Stations, item => item.Id);
        document.HardLimits ??= seed.HardLimits;
    }

    private static void AddMissing<T>(List<T> target, IEnumerable<T> source, Func<T, DefinitionId> id)
    {
        var known = target.Select(id).ToHashSet();
        foreach (var item in source)
            if (known.Add(id(item)))
                target.Add(item);
    }

    private static void ValidateDefinitions(GameDefinitionsDocument document)
    {
        RequireUnique(document.Materials.Select(m=>m.Id),"materials");
        RequireUnique(document.Recipes.Select(r=>r.Id),"recipes");
        RequireUnique(document.Stations.Select(s=>s.Id),"stations");
        if(document.Materials.Count==0)
            throw new InvalidDataException("No registered materials.");
    }

    private static void RequireUnique(IEnumerable<DefinitionId> ids,string name)
    {
        var values=ids.ToArray();
        if(values.Any(id=>string.IsNullOrWhiteSpace(id.Value))||values.Distinct().Count()!=values.Length)
            throw new InvalidDataException($"Invalid or duplicate IDs in {name}.");
    }
}

using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CombatTestTool.Services;

public sealed class CombatTestDefinitionService
{
    private IDefinitionStore? _store;
    private readonly SpeciesDefinitionStore _speciesStore = new();

    public CombatTestDefinitionService()
    {
        InitialSpeciesData.SeedAll(_speciesStore);
    }

    public IDefinitionStore LoadDefinitionStore()
    {
        if (_store is not null)
            return _store;

        var storage = new GameDefinitionsStorage(GameDefinitionsStorage.GetDefaultPath());
        var document = storage.Load();
        var seedDoc = GameDataSeeder.CreateSeedDocument();
        if (ShouldReseedDefinitions(document, seedDoc))
        {
            document = seedDoc;
            storage.Save(document);
        }

        var partService = new StubPartDefinitionService();
        _store = new GameDefinitionStore(document, partService);
        return _store;
    }

    public IReadOnlyList<string> GetSpeciesIds() =>
        new[] { InitialSpeciesData.Human.Id, "orc" };

    public IReadOnlyList<string> GetMaterialIds()
    {
        var store = LoadDefinitionStore();
        if (store is GameDefinitionStore gameStore)
            return gameStore.GetAllMaterials().Select(m => m.Id.ToString()).OrderBy(x => x).ToList();

        return new[] { "mat_iron", "mat_leather", "mat_cloth" };
    }

    public IReadOnlyList<string> GetWeaponArchetypes() =>
        new[] { "Short Sword", "Long Sword", "Axe", "Mace" };

    private static bool ShouldReseedDefinitions(GameDefinitionsDocument loaded, GameDefinitionsDocument seedDoc) =>
        loaded.Materials.Count == 0
        || loaded.Materials.TrueForAll(m => m.MapColor == 0)
        || loaded.Recipes.Count < seedDoc.Recipes.Count
        || loaded.Materials.Count < seedDoc.Materials.Count;
}

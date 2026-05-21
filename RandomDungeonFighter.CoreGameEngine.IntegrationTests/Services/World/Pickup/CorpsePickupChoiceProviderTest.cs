using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.World.Entities;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Services.World.Pickup;

[TestFixture]
public sealed class CorpsePickupChoiceProviderTest
{
    [Test]
    public void TryBuildMenu_IncludesKeyChunksAndWornArmour()
    {
        var storage = new ItemStorageService();
        var characterService = new CharacterService(new InMemoryCharacterStore(), storage);
        var player = new Character { Id = EntityId.New(), Name = "P", Kind = CharacterKind.Player };
        characterService.SetCurrentCharacterLocal(player);

        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var monsterService = new MonsterService(speciesStore, new CorpseTestDefinitionStore(), seed: 1);

        var keyItem = CreateSimpleItem("Dungeon Key");
        keyItem.Tags.Add("key");
        storage.StoreItem(keyItem);

        var armour = CreateWearableGreave();
        storage.StoreItem(armour);

        var corpse = new MonsterInstance { IsActive = true, DepthLevel = 0 };
        corpse.CarriedKeyId = keyItem.ItemId;
        corpse.AddResourceChunk(new ResourceChunkEntity(
            new DefinitionId("mat_iron"),
            0.1, 0.1, 0.1,
            purity: 0.9,
            yield: 1.0));

        var torso = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            0.4, 0.6, 0.2);
        torso.WornItems.Add(new WornItemEntry
        {
            ItemId = armour.ItemId,
            ItemPartId = armour.RootPartId,
            LayerIndex = 0,
            MaterialCategory = "Metal"
        });
        corpse.SetBodyParts([torso]);

        monsterService.LoadDeadMonsters([corpse]);

        var provider = new CorpsePickupChoiceProvider();
        var ctx = new PickupChoiceContext
        {
            Character = player,
            CharacterService = characterService,
            ItemPickup = new WorldItemPickupService(characterService),
            MonsterService = monsterService,
            CorpseListIndex = 0,
            PlayerLocalX = corpse.X,
            PlayerLocalY = corpse.Y,
            PlayerSegmentX = 0,
            PlayerSegmentY = 0,
            SegmentSizeTiles = 64
        };

        Assert.That(provider.TryBuildMenu(ctx, out var menu), Is.True);
        Assert.That(menu.Entries.Count, Is.EqualTo(3));
    }

    [Test]
    public void TryPickupEntry_when_resource_transfer_fails_does_not_clear_corpse_chunks()
    {
        var storage = new ItemStorageService();
        var characterService = new CharacterService(new InMemoryCharacterStore(), storage);
        var player = new Character { Id = EntityId.New(), Name = "P", Kind = CharacterKind.Player };

        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var monsterService = new MonsterService(speciesStore, new CorpseTestDefinitionStore(), seed: 42);

        var corpse = new MonsterInstance { IsActive = true, DepthLevel = 0 };
        var chunk = new ResourceChunkEntity(
            new DefinitionId("mat_iron"), 0.1, 0.1, 0.1, purity: 1.0, yield: 1.0)
        {
            Name = "Ore"
        };
        corpse.AddResourceChunk(chunk);
        monsterService.LoadDeadMonsters([corpse]);

        var provider = new CorpsePickupChoiceProvider();
        var ctx = new PickupChoiceContext
        {
            Character = player,
            CharacterService = characterService,
            ItemPickup = new WorldItemPickupService(characterService),
            MonsterService = monsterService,
            CorpseListIndex = 0,
            PlayerLocalX = corpse.X,
            PlayerLocalY = corpse.Y,
            PlayerSegmentX = 0,
            PlayerSegmentY = 0,
            SegmentSizeTiles = 64
        };

        Assert.That(provider.TryBuildMenu(ctx, out var menu), Is.True);
        var entry = menu.Entries[0];
        var result = provider.TryPickupEntry(ctx, entry);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Message, Is.EqualTo("No space!"));
        Assert.That(corpse.ResourceChunks.Count, Is.EqualTo(1));
    }

    [Test]
    public void TryBuildMenu_when_player_too_far_returns_false()
    {
        var characterService = new CharacterService(new InMemoryCharacterStore(), new ItemStorageService());
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var monsterService = new MonsterService(speciesStore, new CorpseTestDefinitionStore(), seed: 1);

        var corpse = new MonsterInstance { IsActive = true, DepthLevel = 0, X = 10f, Y = 10f };
        corpse.AddResourceChunk(new ResourceChunkEntity(
            new DefinitionId("mat_iron"), 0.1, 0.1, 0.1, purity: 1.0, yield: 1.0));
        monsterService.LoadDeadMonsters([corpse]);

        var provider = new CorpsePickupChoiceProvider();
        var ctx = new PickupChoiceContext
        {
            Character = new Character { Id = EntityId.New(), Kind = CharacterKind.Player },
            CharacterService = characterService,
            ItemPickup = new WorldItemPickupService(characterService),
            MonsterService = monsterService,
            CorpseListIndex = 0,
            PlayerLocalX = 0f,
            PlayerLocalY = 0f,
            PlayerSegmentX = 0,
            PlayerSegmentY = 0,
            SegmentSizeTiles = 64
        };

        Assert.That(provider.TryBuildMenu(ctx, out _), Is.False);
    }

    private static ItemInstance CreateSimpleItem(string name)
    {
        var rootId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), rootId)
        {
            Name = name,
            LifecycleState = ItemLifecycleState.Finalized
        };
        item.Parts[rootId] = new ItemPartComponent(
            rootId,
            new DefinitionId("key"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            0.02, 0.03, 0.005);
        return item;
    }

    private static ItemInstance CreateWearableGreave()
    {
        var rootId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), rootId)
        {
            Name = "Greave",
            LifecycleState = ItemLifecycleState.Finalized,
            IsWearable = true
        };
        item.Parts[rootId] = new ItemPartComponent(
            rootId,
            new DefinitionId("armour_greave"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            0.21, 0.6, 0.21);
        return item;
    }

    private sealed class InMemoryCharacterStore : ICharacterStore
    {
        private CharactersDocument _doc = new();
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(_doc);
        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
        {
            _doc = doc;
            return Task.CompletedTask;
        }
    }

    private sealed class CorpseTestDefinitionStore : IDefinitionStore
    {
        public DefinitionVersion DefinitionVersion => new("v1.0-test");
        public HardLimitsDef Limits => DefaultHardLimits.Create();
        public MaterialDef GetMaterial(DefinitionId id) =>
            TryGetMaterial(id, out var mat) ? mat : throw new KeyNotFoundException(id.Value);
        public bool TryGetMaterial(DefinitionId id, out MaterialDef material)
        {
            material = new MaterialDef(
                id,
                "Iron",
                new MaterialProps(7800, 1, 1, 1, 0, 0, 1, 0),
                CategoryGroup: MaterialCategoryGroup.HeavyLayer);
            return true;
        }
        public PartDef GetPart(DefinitionId id) => throw new NotImplementedException();
        public EffectDef GetEffect(DefinitionId id) => throw new NotImplementedException();
        public SkillDef GetSkill(DefinitionId id) => throw new NotImplementedException();
        public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => throw new NotImplementedException();
        public ProcessingStationDef GetProcessingStation(DefinitionId id) => throw new NotImplementedException();
        public bool TryGetPart(DefinitionId id, out PartDef part) { part = default!; return false; }
        public bool TryGetEffect(DefinitionId id, out EffectDef effect) { effect = default!; return false; }
        public bool TryGetSkill(DefinitionId id, out SkillDef skill) { skill = default!; return false; }
        public bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe) { recipe = default!; return false; }
        public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station) { station = default!; return false; }
        public IReadOnlyList<MaterialDef> GetAllMaterials() => Array.Empty<MaterialDef>();
        public IReadOnlyList<PartDef> GetAllParts() => Array.Empty<PartDef>();
        public IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId) => Enumerable.Empty<ProcessingRecipeDef>();
        public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType) => throw new NotImplementedException();
        public IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId) => Enumerable.Empty<ProcessType>();
    }
}

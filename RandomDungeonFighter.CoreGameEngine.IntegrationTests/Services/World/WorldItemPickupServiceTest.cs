using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Services.World;

[TestFixture]
public sealed class WorldItemPickupServiceTest
{
    private sealed class InMemoryCharacterStore : ICharacterStore
    {
        private CharactersDocument _doc = new();

        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_doc);

        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
        {
            _doc = doc;
            return Task.CompletedTask;
        }
    }

    private static (CharacterService CharacterService, WorldItemPickupService Pickup) CreateServices()
    {
        var store = new InMemoryCharacterStore();
        var itemStorage = new ItemStorageService();
        var characterService = new CharacterService(store, itemStorage);
        var pickup = new WorldItemPickupService(characterService);
        return (characterService, pickup);
    }

    private static Character CreateCharacterWithUpperLeg()
    {
        var character = new Character
        {
            Id = EntityId.New(),
            Name = "Test",
            Kind = CharacterKind.Player,
            SpeciesId = InitialSpeciesData.Human.Id
        };

        var torso = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            0.4, 0.6, 0.2);
        var upperLeg = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            BodyPartType.UpperLeg,
            0.2, 0.5, 0.2);
        character.SetBodyParts([torso, upperLeg]);
        return character;
    }

    private static ItemInstance CreateWearableGreaveItem()
    {
        var rootId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("test"), EntityId.New(), rootId)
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

    private static Character CreateCharacterWithHands(int handCount = 1)
    {
        var character = new Character
        {
            Id = EntityId.New(),
            Name = "Test",
            Kind = CharacterKind.Player,
            SpeciesId = InitialSpeciesData.Human.Id
        };

        var torso = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            0.4, 0.6, 0.2);
        var hands = new BodyPartComponent[handCount];
        for (var i = 0; i < handCount; i++)
        {
            hands[i] = new BodyPartComponent(
                EntityId.New(),
                new DefinitionId("mat_flesh"),
                BodyPartType.Hand,
                0.1, 0.1, 0.1);
        }

        var parts = new List<BodyPartComponent> { torso };
        parts.AddRange(hands);
        character.SetBodyParts(parts);
        return character;
    }

    private static (CharacterService, WorldItemPickupService) CreateServicesWithSpecies()
    {
        var store = new InMemoryCharacterStore();
        var itemStorage = new ItemStorageService();
        var characterService = new CharacterService(store, itemStorage);
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var defs = new ArmourPickupDefinitionStore();
        var pickup = new WorldItemPickupService(
            characterService,
            defs,
            id => speciesStore.HasSpecies(id) ? speciesStore.GetSpecies(id) : null);
        return (characterService, pickup);
    }

    private static ItemInstance CreateWearableArmourItem()
    {
        var rootId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("test"), EntityId.New(), rootId)
        {
            Name = "Iron Chest",
            LifecycleState = ItemLifecycleState.Finalized,
            IsWearable = true
        };
        item.Parts[rootId] = new ItemPartComponent(
            rootId,
            new DefinitionId("armour_chestplate"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            0.3, 0.4, 0.15);
        return item;
    }

    private static ItemInstance CreateSimpleItem(string name = "Test Item")
    {
        var rootId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("test"), EntityId.New(), rootId)
        {
            Name = name,
            LifecycleState = ItemLifecycleState.Finalized
        };
        item.Parts[rootId] = new ItemPartComponent(
            rootId,
            new DefinitionId("part_test"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            0.1, 0.1, 0.1);
        return item;
    }

    private static ItemInstance CreateContainerItem(ItemStorageService storage)
    {
        var rootId = EntityId.New();
        var bag = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("test"), EntityId.New(), rootId)
        {
            Name = "Bag",
            LifecycleState = ItemLifecycleState.Finalized
        };
        var part = new ItemPartComponent(
            rootId,
            new DefinitionId("part_bag"),
            new DefinitionId("mat_cloth"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            0.2, 0.2, 0.2)
        {
            Compartment = new Compartment { MaxVolume = 100, MaxWeight = 100 }
        };
        bag.Parts[rootId] = part;
        storage.StoreItem(bag);
        return bag;
    }

    [Test]
    public void TryAcquireItem_StoresInContainer_WhenContainerHeld()
    {
        var (characterService, pickup) = CreateServices();
        var character = CreateCharacterWithHands();
        var bag = CreateContainerItem(characterService.ItemStorage);
        character.BodyParts.First().HeldItemId = bag.ItemId;
        character.AddOwnedItem(bag.ItemId);
        characterService.SetCurrentCharacterLocal(character);

        var item = CreateSimpleItem();
        var result = pickup.TryAcquireItem(character, item);

        Assert.That(result.Success, Is.True);
        Assert.That(character.OwnsItem(item.ItemId), Is.True);
        Assert.That(bag.Parts[bag.RootPartId].Compartment!.Contents, Does.Contain(item.ItemId));
    }

    [Test]
    public void TryAcquireItem_PlacesInHand_WhenNoContainer()
    {
        var (characterService, pickup) = CreateServices();
        var character = CreateCharacterWithHands();
        characterService.SetCurrentCharacterLocal(character);

        var item = CreateSimpleItem();
        var result = pickup.TryAcquireItem(character, item);

        Assert.That(result.Success, Is.True);
        Assert.That(character.MainHandItemId, Is.EqualTo(item.ItemId));
    }

    [Test]
    public void TryAcquireItem_ReturnsNoSpace_WhenNoHandsAndNoContainer()
    {
        var (characterService, pickup) = CreateServices();
        var character = new Character
        {
            Id = EntityId.New(),
            Name = "Test",
            Kind = CharacterKind.Player
        };
        character.SetBodyParts(Array.Empty<BodyPartComponent>());
        characterService.SetCurrentCharacterLocal(character);

        var item = CreateSimpleItem("New");
        var result = pickup.TryAcquireItem(character, item);

        Assert.That(result.Success, Is.False);
        Assert.That(result.FailReason, Is.EqualTo(PickupFailReason.NoSpace));
    }

    [Test]
    public void TryPickupSalvagePart_WithoutCharacter_ReturnsBrokenPartMessage()
    {
        var (_, pickup) = CreateServices();
        var part = CreateSimpleItem().Parts.Values.First();

        var result = pickup.TryPickupSalvagePart(null, part, new PickupTestDefinitionStore());

        Assert.That(result.Success, Is.True);
        Assert.That(result.Message, Is.EqualTo("Picked up broken part!"));
        Assert.That(result.RemoveFromWorld, Is.True);
    }

    [Test]
    public void TryAcquireItem_AutoWearsArmourOnTorso_WhenWearable()
    {
        var (characterService, pickup) = CreateServicesWithSpecies();
        var character = CreateCharacterWithHands();
        characterService.SetCurrentCharacterLocal(character);

        var armour = CreateWearableArmourItem();
        var result = pickup.TryAcquireItem(character, armour);

        Assert.That(result.Success, Is.True);
        var torso = character.BodyParts.First(bp => bp.PartType == BodyPartType.Torso);
        Assert.That(torso.WornItems.Any(w => w.ItemId == armour.ItemId), Is.True);
    }

    [Test]
    public void TryAcquireItem_EquipsGreaveOnUpperLeg_NotTorso()
    {
        var (characterService, pickup) = CreateServicesWithSpecies();
        var character = CreateCharacterWithUpperLeg();
        characterService.SetCurrentCharacterLocal(character);

        var greave = CreateWearableGreaveItem();
        var result = pickup.TryAcquireItem(character, greave);

        Assert.That(result.Success, Is.True);
        var upperLeg = character.BodyParts.First(bp => bp.PartType == BodyPartType.UpperLeg);
        Assert.That(upperLeg.WornItems.Any(w => w.ItemId == greave.ItemId), Is.True);
        var torso = character.BodyParts.First(bp => bp.PartType == BodyPartType.Torso);
        Assert.That(torso.WornItems.Any(w => w.ItemId == greave.ItemId), Is.False);
    }

    [Test]
    public void TryAcquireItem_WearableWithNoSlots_ReturnsNoSpace()
    {
        var (characterService, pickup) = CreateServicesWithSpecies();
        var character = CreateCharacterWithHands();
        var torso = character.BodyParts.First(bp => bp.PartType == BodyPartType.Torso);
        for (var i = 0; i < 6; i++)
        {
            torso.WornItems.Add(new WornItemEntry
            {
                ItemId = EntityId.New(),
                ItemPartId = EntityId.New(),
                LayerIndex = i,
                MaterialCategory = "Metal"
            });
        }

        characterService.SetCurrentCharacterLocal(character);
        var armour = CreateWearableArmourItem();
        var result = pickup.TryAcquireItem(character, armour);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Message, Is.EqualTo("No space to carry"));
    }

    [Test]
    public void TryPickupPlacedItem_MissingStorage_ReturnsInvalidItem()
    {
        var (characterService, pickup) = CreateServices();
        var character = CreateCharacterWithHands();
        characterService.SetCurrentCharacterLocal(character);

        var result = pickup.TryPickupPlacedItem(character, null, "Mystery");

        Assert.That(result.Success, Is.False);
        Assert.That(result.FailReason, Is.EqualTo(PickupFailReason.InvalidItem));
    }

}

file sealed class ArmourPickupDefinitionStore : IDefinitionStore
{
    public DefinitionVersion DefinitionVersion => new("v1.0-test");
    public HardLimitsDef Limits => throw new NotImplementedException();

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

file sealed class PickupTestDefinitionStore : IDefinitionStore
{
    public DefinitionVersion DefinitionVersion => new("v1.0-test");
    public HardLimitsDef Limits => throw new NotImplementedException();
    public MaterialDef GetMaterial(DefinitionId id) => throw new NotImplementedException();
    public PartDef GetPart(DefinitionId id) => throw new NotImplementedException();
    public EffectDef GetEffect(DefinitionId id) => throw new NotImplementedException();
    public SkillDef GetSkill(DefinitionId id) => throw new NotImplementedException();
    public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => throw new NotImplementedException();
    public ProcessingStationDef GetProcessingStation(DefinitionId id) => throw new NotImplementedException();
    public bool TryGetMaterial(DefinitionId id, out MaterialDef material) { material = default!; return false; }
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

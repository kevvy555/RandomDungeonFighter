using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Creatures.Monsters;

[TestFixture]
public class MonsterServiceDropTest
{
    private MonsterService _service = null!;
    private List<PlacedObject> _placed = null!;
    private VoxelGeometryState _geo = null!;

    [SetUp]
    public void SetUp()
    {
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        _service = new MonsterService(speciesStore, new DropTestDefinitionStore(), seed: 1);

        _placed = [];
        _service.WorldDropService = new WorldDropService(new List<ResourceChunkEntity>(), _placed);

        _geo = new VoxelGeometryState();
        _geo.SetDug(2, 2, 0);
    }

    [Test]
    public void Dead_monster_weapon_drops_at_exact_float_position_not_rounded_tile()
    {
        var weaponId = new EntityId(Guid.NewGuid());
        var monster = BuildDeadArmedMonster(x: 1.7f, y: 2.3f, weaponId);
        _service.LoadMonsters([monster]);

        _service.Update(0f, 0f, 0, 0.016f, _geo, 0, 0f, 0f, 0f);

        Assert.That(_placed, Has.Count.EqualTo(1));
        Assert.That(_placed[0].Position.X, Is.EqualTo(1.7f).Within(0.001f));
        Assert.That(_placed[0].Position.Y, Is.EqualTo(2.3f).Within(0.001f));
        Assert.That(_placed[0].LinkedItemId, Is.EqualTo(weaponId));
    }

    [Test]
    public void Dead_monster_without_weapon_produces_no_drop()
    {
        var monster = new MonsterInstance
        {
            X = 5f,
            Y = 5f,
            State = MonsterState.Dead
        };
        _geo.SetDug(5, 5, 0);
        _service.LoadMonsters([monster]);

        _service.Update(0f, 0f, 0, 0.016f, _geo, 0, 0f, 0f, 0f);

        Assert.That(_placed, Is.Empty);
    }

    [Test]
    public void TryFinalizeHeldWeaponAsScrapDrop_releases_hand_and_adds_world_drop()
    {
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var storage = new ItemStorageService();
        var service = new MonsterService(speciesStore, new DropTestDefinitionStore(), seed: 42, itemStorage: storage);
        var placed = new List<PlacedObject>();
        service.WorldDropService = new WorldDropService(new List<ResourceChunkEntity>(), placed);

        var rootId = EntityId.New();
        var itemId = EntityId.New();
        var weapon = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), itemId, rootId);
        weapon.Parts[rootId] = new ItemPartComponent(
            rootId,
            new DefinitionId("part_test"),
            new DefinitionId("mat_test"),
            mq: 1,
            aq: 1,
            transform: new Transform3D(0, 0, 0, 0, 1, 1, 1),
            durability: new DurabilityState(0.0),
            instability: new InstabilityState(0),
            width: 0.1,
            height: 0.1,
            depth: 0.1,
            densityResolver: _ => 1000.0);
        weapon.LifecycleState = ItemLifecycleState.Broken;
        storage.StoreItem(weapon);

        var hand = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("bone"),
            BodyPartType.Hand,
            width: 0.08,
            height: 0.12,
            depth: 0.04,
            densityResolver: _ => 1050.0)
        {
            HeldItemId = itemId
        };

        var character = new Character { SpeciesId = InitialSpeciesData.Human.Id };
        character.SetBodyParts([hand]);

        var ctx = new DropActorContext(10f, 20f, 0, 0, "human");
        var ok = service.TryFinalizeHeldWeaponAsScrapDrop(character, ctx);

        Assert.That(ok, Is.True);
        Assert.That(character.MainHandItemId, Is.Null);
        Assert.That(placed, Has.Count.EqualTo(1));
        Assert.That(storage.GetItem(itemId)!.IsScrap, Is.True);
    }

    private static MonsterInstance BuildDeadArmedMonster(float x, float y, EntityId weaponId)
    {
        var monster = new MonsterInstance { X = x, Y = y, State = MonsterState.Dead };
        var hand = new BodyPartComponent(
            EntityId.New(), new DefinitionId("bone"), BodyPartType.Hand,
            width: 0.08, height: 0.12, depth: 0.04,
            densityResolver: _ => 1050.0);
        hand.HeldItemId = weaponId;
        monster.SetBodyParts([hand]);
        return monster;
    }

    private sealed class DropTestDefinitionStore : IDefinitionStore
    {
        public DefinitionVersion DefinitionVersion => new("v1.0-test");
        public HardLimitsDef Limits => throw new NotImplementedException();

        public MaterialDef GetMaterial(DefinitionId id) =>
            TryGetMaterial(id, out var mat) ? mat : throw new KeyNotFoundException(id.Value);

        public bool TryGetMaterial(DefinitionId id, out MaterialDef material)
        {
            material = new MaterialDef(
                Id: id,
                DisplayName: "Test",
                Category: MaterialCategory.Organic,
                BaseProps: new MaterialProps(
                    Density: 1000,
                    StructuralStrength: 1,
                    Durability: 1,
                    Flexibility: 1,
                    MagicalAffinity: 0,
                    MagicalConductivity: 0,
                    Stability: 1,
                    InherentEssence: 0));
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

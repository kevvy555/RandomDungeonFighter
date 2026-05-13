using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Creatures.Monsters;

[TestFixture]
public class MonsterServiceDropTest
{
    private MonsterService _service = null!;
    private VoxelGeometryState _geo = null!;

    [SetUp]
    public void SetUp()
    {
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        _service = new MonsterService(speciesStore, new MinimalDefsStub(), seed: 1);

        var dropService = new WorldDropService(
            _service.DroppedItemSink,
            new List<ResourceChunkEntity>(),
            new List<PlacedObject>());
        _service.WorldDropService = dropService;

        _geo = new VoxelGeometryState();
        // Dig the tile that the rounded position maps to (2, 2) so FindCorpsePlacement works.
        _geo.SetDug(2, 2, 0);
    }

    [Test]
    public void Dead_monster_weapon_drops_at_exact_float_position_not_rounded_tile()
    {
        var weaponId = new EntityId(Guid.NewGuid());
        var monster = BuildDeadArmedMonster(x: 1.7f, y: 2.3f, weaponId);
        _service.LoadMonsters([monster]);

        _service.Update(0f, 0f, 0, 0.016f, _geo, 0, 0f, 0f, 0f);

        Assert.That(_service.DroppedItems, Has.Count.EqualTo(1));
        var drop = _service.DroppedItems[0];
        Assert.That(drop.X, Is.EqualTo(1.7f).Within(0.001f), "Drop X should be exact death position, not rounded tile");
        Assert.That(drop.Y, Is.EqualTo(2.3f).Within(0.001f), "Drop Y should be exact death position, not rounded tile");
    }

    [Test]
    public void Dead_monster_weapon_drop_has_rotation_in_valid_range()
    {
        var weaponId = new EntityId(Guid.NewGuid());
        var monster = BuildDeadArmedMonster(x: 1.7f, y: 2.3f, weaponId);
        _service.LoadMonsters([monster]);

        _service.Update(0f, 0f, 0, 0.016f, _geo, 0, 0f, 0f, 0f);

        Assert.That(_service.DroppedItems, Has.Count.EqualTo(1));
        var rotation = _service.DroppedItems[0].Rotation;
        Assert.That(rotation, Is.InRange(0f, MathF.PI * 2f), "Rotation should be within [0, 2pi)");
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

        Assert.That(_service.DroppedItems, Is.Empty);
    }

    [Test]
    public void TryFinalizeHeldWeaponAsScrapDrop_releases_hand_and_adds_world_drop()
    {
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var storage = new ItemStorageService();
        var service = new MonsterService(speciesStore, new MinimalDefsStub(), seed: 42, itemStorage: storage);

        var dropService = new WorldDropService(
            service.DroppedItemSink,
            new List<ResourceChunkEntity>(),
            new List<PlacedObject>());
        service.WorldDropService = dropService;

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
        Assert.That(service.DroppedItems, Has.Count.EqualTo(1));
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
}

file sealed class MinimalDefsStub : IDefinitionStore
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
    public System.Collections.Generic.IReadOnlyList<MaterialDef> GetAllMaterials() => Array.Empty<MaterialDef>();
    public System.Collections.Generic.IReadOnlyList<PartDef> GetAllParts() => Array.Empty<PartDef>();
    public System.Collections.Generic.IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId)
        => System.Linq.Enumerable.Empty<ProcessingRecipeDef>();
    public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType)
        => throw new NotImplementedException();
    public System.Collections.Generic.IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId)
        => System.Linq.Enumerable.Empty<ProcessType>();
}

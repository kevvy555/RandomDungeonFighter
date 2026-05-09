using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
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

file sealed class MinimalDefsStub : Items.Definitions.IDefinitionStore
{
    public Items.Common.DefinitionVersion DefinitionVersion => new("v1.0-test");
    public Items.Definitions.HardLimitsDef Limits => throw new NotImplementedException();
    public Items.Definitions.MaterialDef GetMaterial(Items.Common.DefinitionId id) => throw new NotImplementedException();
    public Items.Definitions.PartDef GetPart(Items.Common.DefinitionId id) => throw new NotImplementedException();
    public Items.Definitions.EffectDef GetEffect(Items.Common.DefinitionId id) => throw new NotImplementedException();
    public Items.Definitions.SkillDef GetSkill(Items.Common.DefinitionId id) => throw new NotImplementedException();
    public Items.Processing.Definitions.ProcessingRecipeDef GetProcessingRecipe(Items.Common.DefinitionId id) => throw new NotImplementedException();
    public Items.Processing.Definitions.ProcessingStationDef GetProcessingStation(Items.Common.DefinitionId id) => throw new NotImplementedException();
    public bool TryGetMaterial(Items.Common.DefinitionId id, out Items.Definitions.MaterialDef material) { material = default!; return false; }
    public bool TryGetPart(Items.Common.DefinitionId id, out Items.Definitions.PartDef part) { part = default!; return false; }
    public bool TryGetEffect(Items.Common.DefinitionId id, out Items.Definitions.EffectDef effect) { effect = default!; return false; }
    public bool TryGetSkill(Items.Common.DefinitionId id, out Items.Definitions.SkillDef skill) { skill = default!; return false; }
    public bool TryGetProcessingRecipe(Items.Common.DefinitionId id, out Items.Processing.Definitions.ProcessingRecipeDef recipe) { recipe = default!; return false; }
    public bool TryGetProcessingStation(Items.Common.DefinitionId id, out Items.Processing.Definitions.ProcessingStationDef station) { station = default!; return false; }
    public System.Collections.Generic.IReadOnlyList<Items.Definitions.MaterialDef> GetAllMaterials() => Array.Empty<Items.Definitions.MaterialDef>();
    public System.Collections.Generic.IReadOnlyList<Items.Definitions.PartDef> GetAllParts() => Array.Empty<Items.Definitions.PartDef>();
    public System.Collections.Generic.IEnumerable<Items.Processing.Definitions.ProcessingRecipeDef> GetRecipesForMaterial(Items.Common.DefinitionId materialId)
        => System.Linq.Enumerable.Empty<Items.Processing.Definitions.ProcessingRecipeDef>();
    public Items.Processing.Definitions.ProcessingRecipeDef GetRecipeForMaterialAndProcess(Items.Common.DefinitionId materialId, Items.Processing.Enums.ProcessType processType)
        => throw new NotImplementedException();
    public System.Collections.Generic.IEnumerable<Items.Processing.Enums.ProcessType> GetAvailableProcessTypesForMaterial(Items.Common.DefinitionId materialId)
        => System.Linq.Enumerable.Empty<Items.Processing.Enums.ProcessType>();
}

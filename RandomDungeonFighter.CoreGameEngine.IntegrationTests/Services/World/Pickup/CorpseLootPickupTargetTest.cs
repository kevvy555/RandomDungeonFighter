using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.World.Entities;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Services.World.Pickup;

[TestFixture]
public sealed class CorpseLootPickupTargetTest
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

    [Test]
    public void TryPickup_delegates_to_popup_path_and_returns_not_in_range()
    {
        var target = new CorpseLootPickupTarget();
        var context = new PickupTileContext
        {
            LocalClickX = 5f,
            LocalClickY = 5f,
            DepthLevel = 0,
            DungeonIndex = 0,
            SegX = 0,
            SegY = 0,
            SegSize = 64,
            TileSize = 72f,
            CreatureSpriteScale = 1f,
            CharacterService = new CharacterService(new InMemoryCharacterStore(), new ItemStorageService()),
            ItemPickup = new WorldItemPickupService(new CharacterService(new InMemoryCharacterStore(), new ItemStorageService())),
            Filter = new PickupEntityFilter { Kind = PickupClickTargetKind.Corpse, ListIndex = 0 }
        };

        var attempt = target.TryPickup(context);

        Assert.That(attempt.Handled, Is.False);
        Assert.That(attempt.Success, Is.False);
    }

    private sealed class PickupTestDefinitionStore : IDefinitionStore
    {
        public DefinitionVersion DefinitionVersion => new("v1.0-test");
        public HardLimitsDef Limits => throw new NotImplementedException();
        public MaterialDef GetMaterial(DefinitionId id) => throw new NotImplementedException();
        public PartDef GetPart(DefinitionId id) => throw new NotImplementedException();
        public EffectDef GetEffect(DefinitionId id) => throw new System.NotImplementedException();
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
}

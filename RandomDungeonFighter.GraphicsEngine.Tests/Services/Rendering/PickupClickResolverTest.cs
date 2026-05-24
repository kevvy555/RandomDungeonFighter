using System.IO;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;
using RandomDungeonFighter.GraphicsEngine.Tests.TestSupport;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class PickupClickResolverTest
{
    [Test]
    public void Draw_layer_order_placedItem_is_topmost_among_floor_pickups()
    {
        Assert.That((int)PickupClickTargetKind.PlacedItem, Is.EqualTo(6));
        Assert.That((int)PickupClickTargetKind.Corpse, Is.EqualTo(0));
    }

    [Test]
    public void TryResolveDepth_ArenaMode_ReturnsZeroDepthWithoutLayout()
    {
        var map = MinimalGameSessionTestHelper.CreateRoomMap(16, 16);
        var world = MinimalGameSessionTestHelper.CreateWorld(map, 8f, 8f);
        var controller = MinimalGameSessionTestHelper.CreateController(world);

        var ok = PickupClickResolver.TryResolveDepth(controller, out var depth, out var dungeon);

        Assert.That(ok, Is.True);
        Assert.That(depth, Is.Zero);
        Assert.That(dungeon, Is.Zero);
    }

    [Test]
    public void TryResolveDepth_UndergroundWithoutLayout_ReturnsFalse()
    {
        var controller = MinimalGameSessionTestHelper.CreateControllerWithDigState(out _);
        controller.RestoreSnapshot(new ControllerSnapshot
        {
            UndergroundMode = true,
            SurfaceMode = false,
            SurfaceModeChecked = true
        });

        Assert.That(PickupClickResolver.TryResolveDepth(controller, out _, out _), Is.False);
    }

    [Test]
    public void CorpseHasPickupEntries_TrueWhenKeyChunksOrWornItemsPresent()
    {
        var empty = new MonsterInstance { IsActive = true };
        Assert.That(PickupClickResolver.CorpseHasPickupEntries(empty), Is.False);

        var withKey = new MonsterInstance { IsActive = true, CarriedKeyId = EntityId.New() };
        Assert.That(PickupClickResolver.CorpseHasPickupEntries(withKey), Is.True);

        var withChunk = new MonsterInstance { IsActive = true };
        withChunk.AddResourceChunk(new ResourceChunkEntity(new DefinitionId("mat_gold"), 0.1, 0.1, 0.1, 1.0, 1.0));
        Assert.That(PickupClickResolver.CorpseHasPickupEntries(withChunk), Is.True);
    }

    [Test]
    public void Resolve_ReturnsTopmostPlacedBodyPartAtClick()
    {
        var controller = MinimalGameSessionTestHelper.CreateControllerWithDigState(out var digState);
        digState.PlacedObjects.Add(CreateBodyPart(9f, 9f));
        digState.PlacedObjects.Add(CreateBodyPart(9f, 9f));

        var target = PickupClickResolver.Resolve(
            clickX: 9f,
            clickY: 9f,
            controller,
            monsterService: null,
            definitionStore: null,
            tileSize: 72f,
            creatureSpriteScale: 1f);

        Assert.That(target, Is.Not.Null);
        Assert.That(target!.Value.Kind, Is.EqualTo(PickupClickTargetKind.PlacedBodyPart));
        Assert.That(target!.Value.ListIndex, Is.EqualTo(1));
    }

    [Test]
    public void Resolve_ReturnsPlacedBodyPartWhenItemMisses()
    {
        var controller = MinimalGameSessionTestHelper.CreateControllerWithDigState(out var digState);
        digState.PlacedObjects.Add(CreateBodyPart(9f, 9f));

        var target = PickupClickResolver.Resolve(
            9f, 9f, controller, null, null, tileSize: 72f, creatureSpriteScale: 1f);

        Assert.That(target, Is.Not.Null);
        Assert.That(target!.Value.Kind, Is.EqualTo(PickupClickTargetKind.PlacedBodyPart));
    }

    [Test]
    public void Resolve_ReturnsResourceChunkWhenLayoutMatchesDepth()
    {
        var controller = MinimalGameSessionTestHelper.CreateControllerWithDigState(out var digState);
        var layout = new SphereDungeonLayout();
        layout.Levels.Add(new SphereDungeonLayout.LevelInfo(0, AbsZ: 0, WorldZ: 0, CrossSectionRadiusTiles: 32));
        digState.DungeonLayout = layout;
        digState.ResourceChunks.Add(new ResourceChunkEntity(new DefinitionId("mat_iron"), 1.0, 1.0, 1.0, 1.0, 1.0)
        {
            X = 8,
            Y = 8,
            Z = 0,
            IsActive = true
        });

        var target = PickupClickResolver.Resolve(
            8f, 8f, controller, null, null, tileSize: 72f, creatureSpriteScale: 1f);

        Assert.That(target, Is.Not.Null);
        Assert.That(target!.Value.Kind, Is.EqualTo(PickupClickTargetKind.ResourceChunk));
    }

    [Test]
    public void Resolve_ReturnsCorpseWhenPlayerWithinLootRange()
    {
        var controller = MinimalGameSessionTestHelper.CreateControllerWithDigState(out _);
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var defs = CreateStubDefinitions();
        var monsters = new MonsterService(speciesStore, defs, seed: 1);
        var corpse = new MonsterInstance
        {
            X = 9f,
            Y = 8f,
            DepthLevel = 0,
            DungeonIndex = 0,
            State = MonsterState.Dead,
            IsActive = true,
            IsDead = true,
            CarriedKeyId = EntityId.New()
        };
        monsters.LoadDeadMonsters([corpse]);

        var target = PickupClickResolver.Resolve(
            9f, 8f, controller, monsters, defs, tileSize: 72f, creatureSpriteScale: 1f);

        Assert.That(target, Is.Not.Null);
        Assert.That(target!.Value.Kind, Is.EqualTo(PickupClickTargetKind.Corpse));
        Assert.That(target!.Value.EntityId, Is.EqualTo(corpse.Id));
    }

    [Test]
    public void IsCorpseClickOutOfLootRange_TrueWhenCorpseHitButPlayerTooFar()
    {
        var controller = MinimalGameSessionTestHelper.CreateControllerWithDigState(out _);
        controller.Session.World.Player.X = 5f;
        controller.Session.World.Player.Y = 5f;

        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var defs = CreateStubDefinitions();
        var monsters = new MonsterService(speciesStore, defs, seed: 1);
        monsters.LoadDeadMonsters([
            new MonsterInstance
            {
                X = 12f,
                Y = 5f,
                DepthLevel = 0,
                DungeonIndex = 0,
                State = MonsterState.Dead,
                IsActive = true,
                IsDead = true,
                CarriedKeyId = EntityId.New()
            }
        ]);

        var outOfRange = PickupClickResolver.IsCorpseClickOutOfLootRange(
            12f, 5f, controller, monsters, tileSize: 72f, creatureSpriteScale: 1f);

        Assert.That(outOfRange, Is.True);
    }

    private static PlacedObject CreateBodyPart(float x, float y) =>
        new()
        {
            ObjectId = Guid.NewGuid(),
            Category = PlacedObjectCategory.BodyPart,
            Location = PlacedLocationContext.Dungeon,
            Position = new LocalPosition(x, y, 0),
            DepthLevel = 0,
            DungeonIndex = 0,
            PartType = BodyPartType.Hand.ToString(),
            DisplayName = "Hand",
            IsActive = true
        };

    private static StubDefinitionStore CreateStubDefinitions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-pickup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new StubDefinitionStore(partSvc, new StubMaterialDefinitionService());
    }
}

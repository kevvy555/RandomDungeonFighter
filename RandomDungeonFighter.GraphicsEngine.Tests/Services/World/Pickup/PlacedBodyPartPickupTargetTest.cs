using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.GraphicsEngine.Services.World.Pickup;
using RandomDungeonFighter.GraphicsEngine.Tests.TestSupport;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.World.Pickup;

[TestFixture]
public sealed class PlacedBodyPartPickupTargetTest
{
    [Test]
    public async Task TryPickup_NoCharacter_ReturnsFailed()
    {
        var store = new InMemoryCharacterStore();
        var charService = new CharacterService(store, new ItemStorageService());
        var pickup = new WorldItemPickupService(charService);
        var target = new PlacedBodyPartPickupTarget(charService, pickup);
        var digState = new CelestialBodyState();
        digState.PlacedObjects.Add(CreateBodyPart(8f, 8f));

        var context = BuildContext(charService, pickup, digState, filterIndex: 0);
        var result = target.TryPickup(context);

        Assert.That(result.Message, Does.Contain("No character"));
    }

    [Test]
    public async Task TryPickup_FilteredBodyPart_RemovesFromDigState()
    {
        var store = new InMemoryCharacterStore();
        var heroId = EntityId.New();
        var hero = new Character { Id = heroId, Name = "Hero", Kind = CharacterKind.Player };
        await store.SaveAsync(new CharactersDocument
        {
            CurrentCharacterId = heroId.Value,
            Characters = [hero.ToDto()]
        });

        var charService = new CharacterService(store, new ItemStorageService());
        await charService.RestoreCurrentCharacterAsync();
        var pickup = new WorldItemPickupService(charService);
        var target = new PlacedBodyPartPickupTarget(charService, pickup);

        var digState = new CelestialBodyState();
        digState.PlacedObjects.Add(CreateBodyPart(8f, 8f));

        var context = BuildContext(charService, pickup, digState, filterIndex: 0);
        var result = target.TryPickup(context);

        Assert.That(result.Success, Is.True);
        Assert.That(digState.PlacedObjects, Is.Empty);
    }

    [Test]
    public void TryPickup_WrongFilterKind_ReturnsNotInRange()
    {
        var store = new InMemoryCharacterStore();
        var charService = new CharacterService(store, new ItemStorageService());
        var pickup = new WorldItemPickupService(charService);
        var target = new PlacedBodyPartPickupTarget(charService, pickup);
        var digState = new CelestialBodyState();
        digState.PlacedObjects.Add(CreateBodyPart(8f, 8f));

        var context = BuildContext(
            charService,
            pickup,
            digState,
            filterIndex: 0,
            filterKind: PickupClickTargetKind.PlacedItem);

        Assert.That(target.TryPickup(context).Success, Is.False);
        Assert.That(digState.PlacedObjects, Has.Count.EqualTo(1));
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
            DisplayName = "Severed hand",
            IsActive = true,
            Mass = 1f
        };

    private static PickupTileContext BuildContext(
        CharacterService characterService,
        WorldItemPickupService itemPickup,
        CelestialBodyState digState,
        int filterIndex,
        PickupClickTargetKind filterKind = PickupClickTargetKind.PlacedBodyPart) =>
        new()
        {
            LocalClickX = 8f,
            LocalClickY = 8f,
            DepthLevel = 0,
            SegX = 0,
            SegY = 0,
            SegSize = 16,
            CharacterService = characterService,
            ItemPickup = itemPickup,
            DigState = digState,
            DungeonIndex = 0,
            ActiveLocation = PlacedLocationContext.Dungeon,
            TileSize = 72f,
            CreatureSpriteScale = 1f,
            Filter = new PickupEntityFilter { Kind = filterKind, ListIndex = filterIndex }
        };
}

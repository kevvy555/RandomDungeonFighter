using System.Reflection;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.Services.World;
using RandomDungeonFighter.GraphicsEngine.Tests.TestSupport;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.World;

[TestFixture]
public sealed class DungeonWorldDropProviderTest
{
    [Test]
    public void GetOrCreate_ReturnsSameInstanceOnSecondCall()
    {
        var map = MinimalGameSessionTestHelper.CreateRoomMap(16, 16);
        var world = MinimalGameSessionTestHelper.CreateWorld(map, 8.5f, 8.5f);
        var controller = MinimalGameSessionTestHelper.CreateController(world, 16);
        var drops = new DungeonDropRuntime();

        var provider = new DungeonWorldDropProvider(controller, drops);
        var first = provider.GetOrCreate();
        var second = provider.GetOrCreate();

        Assert.That(first, Is.Not.Null);
        Assert.That(second, Is.SameAs(first));
        Assert.That(drops.WorldDropService, Is.SameAs(first));
    }

    [Test]
    public void ResolveDropLocationContext_SurfaceMode_ReturnsSurface()
    {
        var map = MinimalGameSessionTestHelper.CreateRoomMap(16, 16);
        var world = MinimalGameSessionTestHelper.CreateWorld(map, 8.5f, 8.5f);
        var controller = MinimalGameSessionTestHelper.CreateController(world, 16);
        SetSurfaceMode(controller, surface: true);

        var provider = new DungeonWorldDropProvider(controller, new DungeonDropRuntime());
        Assert.That(provider.ResolveDropLocationContext(), Is.EqualTo(PlacedLocationContext.Surface));
    }

    [Test]
    public void ResolveDropLocationContext_Underground_ReturnsDungeon()
    {
        var map = MinimalGameSessionTestHelper.CreateRoomMap(16, 16);
        var world = MinimalGameSessionTestHelper.CreateWorld(map, 8.5f, 8.5f);
        var controller = MinimalGameSessionTestHelper.CreateController(world, 16);
        SetSurfaceMode(controller, surface: false);

        var provider = new DungeonWorldDropProvider(controller, new DungeonDropRuntime());
        Assert.That(provider.ResolveDropLocationContext(), Is.EqualTo(PlacedLocationContext.Dungeon));
    }

    private static void SetSurfaceMode(GameSessionController controller, bool surface)
    {
        var field = typeof(GameSessionController).GetField("_surfaceMode", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null);
        field!.SetValue(controller, surface);
    }
}

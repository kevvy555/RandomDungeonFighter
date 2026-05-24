using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class DungeonTileTextureManagerTest
{
    private GraphicsDevice? _device;

    [OneTimeSetUp]
    public void FixtureSetUp()
    {
        var pp = new PresentationParameters
        {
            BackBufferWidth = 64,
            BackBufferHeight = 64,
            BackBufferFormat = SurfaceFormat.Color,
            DepthStencilFormat = DepthFormat.None,
            IsFullScreen = false,
        };
        _device = new GraphicsDevice(GraphicsAdapter.DefaultAdapter, GraphicsProfile.HiDef, pp);
    }

    [OneTimeTearDown]
    public void FixtureTearDown() => _device?.Dispose();

    private static Texture2D SolidTexture(GraphicsDevice device, int w, int h)
    {
        var tex = new Texture2D(device, w, h, false, SurfaceFormat.Color);
        tex.SetData(Enumerable.Repeat(Color.White, w * h).ToArray());
        return tex;
    }

    private static void InjectCorridorSets(DungeonTileTextureManager mgr, params Texture2D[][] sets)
    {
        var field = typeof(DungeonTileTextureManager).GetField("_corridorSets", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null);
        var list = (List<List<Texture2D>>)field!.GetValue(mgr)!;
        list.Clear();
        foreach (var set in sets)
            list.Add(set.ToList());
        typeof(DungeonTileTextureManager)
            .GetField("_loaded", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(mgr, true);
    }

    private static void InjectRoomTiles(DungeonTileTextureManager mgr, params Texture2D[] tiles)
    {
        var field = typeof(DungeonTileTextureManager).GetField("_roomTiles", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null);
        var list = (List<Texture2D>)field!.GetValue(mgr)!;
        list.Clear();
        list.AddRange(tiles);
    }

    [Test]
    public void IsLoaded_BeforeLoad_IsFalse()
    {
        var mgr = new DungeonTileTextureManager(null);
        Assert.That(mgr.IsLoaded, Is.False);
    }

    [Test]
    public void GetCorridorSetForLevel_IsDeterministicPerDepth()
    {
        var mgr = new DungeonTileTextureManager(null);
        var setA = new[] { SolidTexture(_device!, 4, 4), SolidTexture(_device!, 4, 4) };
        var setB = new[] { SolidTexture(_device!, 8, 8) };
        InjectCorridorSets(mgr, setA, setB);

        var first = mgr.GetCorridorSetForLevel(3);
        var second = mgr.GetCorridorSetForLevel(3);

        Assert.That(first, Is.EqualTo(second));
        Assert.That(first, Is.InRange(0, 1));
    }

    [Test]
    public void GetCorridorTile_SelectsDeterministicTileWithinSet()
    {
        var mgr = new DungeonTileTextureManager(null);
        var tiles = new[] { SolidTexture(_device!, 4, 4), SolidTexture(_device!, 4, 4), SolidTexture(_device!, 4, 4) };
        InjectCorridorSets(mgr, tiles);

        var tex1 = mgr.GetCorridorTile(depthLevel: 0, absX: 10, absY: 20);
        var tex2 = mgr.GetCorridorTile(depthLevel: 0, absX: 10, absY: 20);
        var tex3 = mgr.GetCorridorTile(depthLevel: 0, absX: 99, absY: 99);

        Assert.That(tex2, Is.SameAs(tex1));
        Assert.That(tex3, Is.Not.Null);
    }

    [Test]
    public void GetRoomTile_IsDeterministicPerStructure()
    {
        var mgr = new DungeonTileTextureManager(null);
        InjectRoomTiles(mgr,
            SolidTexture(_device!, 16, 16),
            SolidTexture(_device!, 32, 32));

        var first = mgr.GetRoomTile(structureId: 42);
        var second = mgr.GetRoomTile(structureId: 42);
        var other = mgr.GetRoomTile(structureId: 99);

        Assert.That(second, Is.SameAs(first));
        Assert.That(other, Is.Not.Null);
    }

    [Test]
    public void GetMaterialTexture_ReturnsInjectedRegistration()
    {
        var mgr = new DungeonTileTextureManager(null);
        var granite = SolidTexture(_device!, 8, 8);
        var field = typeof(DungeonTileTextureManager).GetField("_materialTextures", BindingFlags.Instance | BindingFlags.NonPublic);
        var dict = (Dictionary<string, Texture2D>)field!.GetValue(mgr)!;
        dict["mat_granite"] = granite;

        Assert.That(mgr.GetMaterialTexture(new DefinitionId("mat_granite")), Is.SameAs(granite));
        Assert.That(mgr.GetMaterialTexture(default), Is.Null);
    }
}

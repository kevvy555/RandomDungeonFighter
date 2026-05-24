using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class SeveredLimbManagerTest
{
    private GraphicsDevice? _device;
    private Texture2D? _pixel;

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
        _pixel = new Texture2D(_device, 1, 1);
        _pixel.SetData([Color.White]);
    }

    [OneTimeTearDown]
    public void FixtureTearDown()
    {
        _pixel?.Dispose();
        _device?.Dispose();
    }

    [Test]
    public void PartTypeToSize_ReturnsExpectedLegacySizes()
    {
        Assert.That(SeveredLimbManager.PartTypeToSize(BodyPartType.Torso), Is.EqualTo(64f));
        Assert.That(SeveredLimbManager.PartTypeToSize(BodyPartType.Head), Is.EqualTo(48f));
        Assert.That(SeveredLimbManager.PartTypeToSize(BodyPartType.Eye), Is.EqualTo(16f));
    }

    [Test]
    public void LoadTextures_LoadsEachSpeciesOnce()
    {
        var paths = new List<string>();
        var mgr = new SeveredLimbManager();
        mgr.LoadTextures(path =>
        {
            paths.Add(path);
            return null;
        }, "Orc");
        var afterFirst = paths.Count;
        mgr.LoadTextures(path =>
        {
            paths.Add(path);
            return null;
        }, "Orc");

        Assert.That(afterFirst, Is.GreaterThan(0));
        Assert.That(paths.Count, Is.EqualTo(afterFirst));
        Assert.That(paths, Does.Contain("Images/Creatures/Orc/Limbs/Head"));
    }

    [Test]
    public void GetTexture_PrefersMatchingSpeciesTexture()
    {
        var head = new Texture2D(_device!, 8, 8);
        var mgr = new SeveredLimbManager();
        mgr.LoadTextures(path =>
            path.EndsWith("/Head", StringComparison.Ordinal) ? head : null, "Wolf");

        Assert.That(mgr.GetTexture(BodyPartType.Head, "Wolf"), Is.SameAs(head));
        Assert.That(mgr.GetTexture(BodyPartType.Head, "Other"), Is.SameAs(head));
    }

    [Test]
    public void Update_LandingInvokesCallbackAndRemovesProjectile()
    {
        var landed = false;
        var mgr = new SeveredLimbManager
        {
            ResolveLandingNear = (x, y, _, _) => (x, y),
            WorldToScreen = (x, y) => (x * 32f, y * 32f),
            OnLanded = (_, _, _, _, _, _, _, _, _, _) => landed = true
        };
        mgr.Init(_pixel);
        mgr.Spawn(
            screenX: 100f,
            screenY: 100f,
            partType: BodyPartType.Hand,
            mass: 1.0,
            damageDealt: 10.0,
            directionX: 1f,
            directionY: 0f,
            worldX: 8f,
            worldY: 8f,
            depthLevel: 0,
            dungeonIndex: 0,
            tileSize: 32f);

        Assert.That(mgr.Projectiles, Has.Count.EqualTo(1));
        mgr.Update(5f);

        Assert.That(landed, Is.True);
        Assert.That(mgr.Projectiles, Is.Empty);
    }

    [Test]
    public void Draw_DebugModeWithPixel_DoesNotThrow()
    {
        var mgr = new SeveredLimbManager { WorldToScreen = (x, y) => (x, y) };
        mgr.Init(_pixel);
        mgr.Spawn(50f, 50f, BodyPartType.Foot, 1, 5, 1f, 0f, 4f, 4f, 0, 0, 32f);

        var batch = new SpriteBatch(_device!);
        batch.Begin();
        try
        {
            Assert.DoesNotThrow(() => mgr.Draw(batch, isDebugMode: true));
        }
        finally
        {
            batch.End();
            batch.Dispose();
        }
    }
}

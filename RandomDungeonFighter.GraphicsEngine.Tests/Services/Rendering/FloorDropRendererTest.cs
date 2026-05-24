using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services.Models;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;
using RandomDungeonFighter.GraphicsEngine.Tests.TestSupport;
namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class FloorDropRendererTest
{
    private GraphicsDevice? _device;
    private Texture2D? _pixel;
    private SpriteBatch? _spriteBatch;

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
        _spriteBatch = new SpriteBatch(_device);
    }

    [OneTimeTearDown]
    public void FixtureTearDown()
    {
        _spriteBatch?.Dispose();
        _pixel?.Dispose();
        _device?.Dispose();
    }
    [Test]
    public void MatchesDepth_returns_true_when_levels_equal()
    {
        Assert.That(FloorDropDepthFilter.MatchesDepth(2, 2), Is.True);
    }

    [Test]
    public void MatchesDepth_returns_false_when_levels_differ()
    {
        Assert.That(FloorDropDepthFilter.MatchesDepth(1, 2), Is.False);
    }

    [Test]
    public void HashChunkSeed_is_deterministic_for_position()
    {
        var a = FloorDropDrawPolicy.HashChunkSeed(10.5f, 20.25f);
        var b = FloorDropDrawPolicy.HashChunkSeed(10.5f, 20.25f);
        Assert.That(b, Is.EqualTo(a));
    }

    [Test]
    public void ResolveSplatMaskIndex_wraps_with_variant_count()
    {
        var index = FloorDropDrawPolicy.ResolveSplatMaskIndex(3f, 7f, FloorDropDrawPolicy.SplatVariants);
        Assert.That(index, Is.InRange(0, FloorDropDrawPolicy.SplatVariants - 1));
    }

    [Test]
    public void ComputeResourceChunkDropPixels_scales_with_volume()
    {
        var small = DungeonTileDrawPolicy.ComputeResourceChunkDropPixels(64f, 0.001);
        var large = DungeonTileDrawPolicy.ComputeResourceChunkDropPixels(64f, 8.0);
        Assert.That(large, Is.GreaterThan(small));
        Assert.That(small, Is.GreaterThanOrEqualTo(1));
    }

    [Test]
    public void ComputeChunkScreenRect_aligns_with_tile_grid()
    {
        var rect = DungeonTileDrawPolicy.ComputeChunkScreenRect(new Vector2(0, 0), 2f, 3f, 32f, 10);
        Assert.That(rect.X, Is.EqualTo(2 * 32 - 5));
        Assert.That(rect.Y, Is.EqualTo(3 * 32 - 5));
    }

    [Test]
    public void DrawFloorChunks_NoResourceChunks_DoesNotThrow()
    {
        var controller = MinimalGameSessionTestHelper.CreateControllerWithDigState(out _);
        var renderer = new FloorDropRenderer(
            controller,
            definitionStore: null,
            monsterService: null,
            droppedParts: [],
            droppedLimbs: [],
            getItemVisualCache: null,
            getTileSize: () => 32f,
            getCreatureSpriteScale: () => 1f,
            getPx: () => _pixel,
            getFont: () => null);

        _spriteBatch!.Begin();
        try
        {
            Assert.DoesNotThrow(() => renderer.DrawFloorChunks(_spriteBatch, Vector2.Zero));
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawDroppedLimbs_FallbackLimbList_DrawsWithoutTexture()
    {
        var map = MinimalGameSessionTestHelper.CreateRoomMap(16, 16);
        var world = MinimalGameSessionTestHelper.CreateWorld(map, 8f, 8f);
        var controller = MinimalGameSessionTestHelper.CreateController(world);
        var droppedLimbs = new List<DroppedLimb>
        {
            new()
            {
                WorldX = 8f,
                WorldY = 8f,
                DepthLevel = 0,
                PartType = BodyPartType.Head,
                DrawSize = 24f
            }
        };

        var renderer = new FloorDropRenderer(
            controller,
            null,
            null,
            [],
            droppedLimbs,
            null,
            () => 32f,
            () => 1f,
            () => _pixel,
            () => null);

        _spriteBatch!.Begin();
        try
        {
            Assert.DoesNotThrow(() =>
                renderer.DrawDroppedLimbs(_spriteBatch, Vector2.Zero, segX: 0, segY: 0, segSize: 16, depthLevel: 0));
        }
        finally
        {
            _spriteBatch.End();
        }
    }
}

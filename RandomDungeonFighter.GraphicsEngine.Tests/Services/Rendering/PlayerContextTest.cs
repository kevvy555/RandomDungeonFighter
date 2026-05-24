using Microsoft.Xna.Framework;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class PlayerContextTest
{
    [Test]
    public void WorldToScreen_ArenaMode_AppliesHalfTileVerticalOffset()
    {
        var ctx = new PlayerContext(
            playerAbsX: 10f,
            playerAbsY: 20f,
            playerAbsZ: 0,
            depthLevel: 0,
            dungeonIndex: 0,
            segOffsetX: 0,
            segOffsetY: 0,
            geometry: null,
            doors: null,
            digState: null);

        var (sx, sy) = ctx.WorldToScreen(5.0, 6.0, tileSize: 32f, cameraPx: Vector2.Zero);

        Assert.That(sx, Is.EqualTo(160f).Within(1e-4f));
        Assert.That(sy, Is.EqualTo(176f).Within(1e-4f));
    }

    [Test]
    public void WorldToScreen_DungeonMode_SubtractsSegmentOffsetAndCamera()
    {
        var ctx = new PlayerContext(
            playerAbsX: 100f,
            playerAbsY: 200f,
            playerAbsZ: 5,
            depthLevel: 1,
            dungeonIndex: 0,
            segOffsetX: 64,
            segOffsetY: 128,
            geometry: null,
            doors: null,
            digState: null);

        var (sx, sy) = ctx.WorldToScreen(66.0, 130.0, tileSize: 16f, cameraPx: new Vector2(10f, 20f));

        Assert.That(sx, Is.EqualTo(22f).Within(1e-4f));
        Assert.That(sy, Is.EqualTo(4f).Within(1e-4f));
    }

    [Test]
    public void Constructor_PreservesReadonlyFields()
    {
        var ctx = new PlayerContext(1f, 2f, 3, 4, 5, 6, 7, null, null, null);

        Assert.Multiple(() =>
        {
            Assert.That(ctx.PlayerAbsX, Is.EqualTo(1f));
            Assert.That(ctx.PlayerAbsY, Is.EqualTo(2f));
            Assert.That(ctx.PlayerAbsZ, Is.EqualTo(3));
            Assert.That(ctx.DepthLevel, Is.EqualTo(4));
            Assert.That(ctx.DungeonIndex, Is.EqualTo(5));
            Assert.That(ctx.SegOffsetX, Is.EqualTo(6));
            Assert.That(ctx.SegOffsetY, Is.EqualTo(7));
        });
    }
}

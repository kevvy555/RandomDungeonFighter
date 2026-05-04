using Microsoft.Xna.Framework;
using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class DungeonTileScreenMathTest
{
    [Test]
    public void WorldTileToScreenPixel_MatchesOriginPlusLocalTileTimesSize()
    {
        const int segX = 1;
        const int segY = 0;
        const int segSize = 32;
        const float tile = 16f;
        var origin = new Vector2(40f, 50f);

        var worldX = segX * segSize + 5.25f;
        var worldY = segY * segSize + 7f;
        var p = DungeonTileScreenMath.WorldTileToScreenPixel(
            worldX, worldY, segX, segY, segSize, tile, origin);

        var localX = worldX - segX * segSize;
        var localY = worldY - segY * segSize;
        Assert.That(p.X, Is.EqualTo(origin.X + localX * tile).Within(1e-4f));
        Assert.That(p.Y, Is.EqualTo(origin.Y + localY * tile).Within(1e-4f));
    }

    [Test]
    public void WorldTileToScreenPixel_SegmentOffsetShiftsWorldIntoLocalGrid()
    {
        const float tile = 32f;
        var origin = new Vector2(0f, 0f);
        var worldX = 64f;
        var worldY = 10f;

        var p = DungeonTileScreenMath.WorldTileToScreenPixel(
            worldX, worldY, segmentIndexX: 2, segmentIndexY: 0, segmentSizeTiles: 32, tile, origin);

        Assert.That(p.X, Is.EqualTo((64f - 64f) * tile).Within(1e-4f));
        Assert.That(p.Y, Is.EqualTo(10f * tile).Within(1e-4f));
    }
}

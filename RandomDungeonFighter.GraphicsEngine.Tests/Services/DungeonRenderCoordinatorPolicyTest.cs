using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Services;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services;

[TestFixture]
public sealed class DungeonRenderCoordinatorPolicyTest
{
    [Test]
    public void ComputeCenteredHudTextX_centers_measured_width()
    {
        Assert.That(DungeonRenderCoordinatorPolicy.ComputeCenteredHudTextX(1000, 100), Is.EqualTo(450f));
        Assert.That(DungeonRenderCoordinatorPolicy.ComputeCenteredHudTextX(800, 800), Is.EqualTo(0f));
    }

    [Test]
    public void DrawFloorChunksAndPlayerInOrder_draws_chunks_before_player()
    {
        var order = new List<string>();
        DungeonRenderCoordinatorPolicy.DrawFloorChunksAndPlayerInOrder(
            () => order.Add("chunks"),
            () => order.Add("player"));
        Assert.That(order, Is.EqualTo(new[] { "chunks", "player" }));
    }

    [Test]
    public void ClampLegacyCamera_clamps_to_map_bounds()
    {
        var clamped = DungeonRenderCoordinatorPolicy.ClampLegacyCamera(
            new Microsoft.Xna.Framework.Vector2(500f, 400f),
            mapWidthPx: 200f,
            mapHeightPx: 150f,
            viewportWidth: 100,
            viewportHeight: 80);
        Assert.That(clamped.X, Is.EqualTo(100f));
        Assert.That(clamped.Y, Is.EqualTo(70f));
    }

    [Test]
    public void SmoothCamera_moves_toward_desired()
    {
        var current = new Microsoft.Xna.Framework.Vector2(0f, 0f);
        var desired = new Microsoft.Xna.Framework.Vector2(100f, 50f);
        var next = DungeonRenderCoordinatorPolicy.SmoothCamera(current, desired, smoothingFactor: 0.5f);
        Assert.That(next.X, Is.EqualTo(50f));
        Assert.That(next.Y, Is.EqualTo(25f));
    }

    [Test]
    public void SnapCameraToPixel_rounds_components()
    {
        var snapped = DungeonRenderCoordinatorPolicy.SnapCameraToPixel(new Microsoft.Xna.Framework.Vector2(10.6f, 20.4f));
        Assert.That(snapped.X, Is.EqualTo(11f));
        Assert.That(snapped.Y, Is.EqualTo(20f));
    }

    [Test]
    public void ComputeSwingHudY_adds_top_margin_to_text_height() =>
        Assert.That(DungeonRenderCoordinatorPolicy.ComputeSwingHudY(24f), Is.EqualTo(44f));
}

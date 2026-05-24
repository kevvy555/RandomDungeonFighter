using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Services;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services;

/// <summary>
/// Tests for <see cref="DungeonRenderCoordinator"/>.
/// Full instantiation requires MonoGame/Nez infrastructure (GPU + content pipeline), so these tests
/// verify constants and configuration values that have game-design significance.
/// </summary>
[TestFixture]
public sealed class DungeonRenderCoordinatorTest
{
    [Test]
    public void Camera_smoothing_is_positive()
    {
        Assert.That(DungeonRenderCoordinator.CameraSmoothing, Is.GreaterThan(0f));
    }

    [Test]
    public void Camera_smoothing_is_a_reasonable_lerp_factor()
    {
        // Values outside this range produce either no smoothing (<1) or
        // teleport-like snapping (>60), which are design defects.
        Assert.That(DungeonRenderCoordinator.CameraSmoothing, Is.InRange(1f, 60f));
    }

    [Test]
    public void ComputeCenteredHudTextX_delegates_to_policy()
    {
        Assert.That(DungeonRenderCoordinator.ComputeCenteredHudTextX(1000, 100), Is.EqualTo(450f));
        Assert.That(
            DungeonRenderCoordinator.ComputeCenteredHudTextX(800, 800),
            Is.EqualTo(DungeonRenderCoordinatorPolicy.ComputeCenteredHudTextX(800, 800)));
    }

    [Test]
    public void Swing_hud_top_margin_matches_policy()
    {
        Assert.That(DungeonRenderCoordinator.SwingHudTopMarginPixels, Is.EqualTo(DungeonRenderCoordinatorPolicy.SwingHudTopMarginPixels));
        Assert.That(DungeonRenderCoordinator.SwingHudTopMarginPixels, Is.GreaterThan(0f));
    }

    [Test]
    public void DrawFloorChunksAndPlayerInOrder_invokes_floor_chunks_before_player_pass()
    {
        var order = new System.Collections.Generic.List<string>();
        DungeonRenderCoordinatorPolicy.DrawFloorChunksAndPlayerInOrder(
            () => order.Add("chunks"),
            () => order.Add("player"));
        Assert.That(order, Is.EqualTo(new[] { "chunks", "player" }));
    }
}

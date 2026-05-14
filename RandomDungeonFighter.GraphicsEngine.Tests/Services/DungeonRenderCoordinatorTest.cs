using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Services;
using System.Reflection;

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
    public void ComputeCenteredHudTextX_centers_measured_string_width()
    {
        Assert.That(DungeonRenderCoordinator.ComputeCenteredHudTextX(1000, 100), Is.EqualTo(450f));
        Assert.That(DungeonRenderCoordinator.ComputeCenteredHudTextX(800, 800), Is.EqualTo(0f));
    }

    [Test]
    public void Swing_hud_top_margin_is_positive()
    {
        Assert.That(DungeonRenderCoordinator.SwingHudTopMarginPixels, Is.GreaterThan(0f));
    }

    [Test]
    public void DrawFloorChunksAndPlayerInOrder_invokes_floor_chunks_before_player_pass()
    {
        var method = typeof(DungeonRenderCoordinator).GetMethod(
            "DrawFloorChunksAndPlayerInOrder",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.That(method, Is.Not.Null);

        var order = new System.Collections.Generic.List<string>();
        Action drawChunks = () => order.Add("chunks");
        Action drawPlayer = () => order.Add("player");

        method!.Invoke(null, [drawChunks, drawPlayer]);

        Assert.That(order, Is.EqualTo(new[] { "chunks", "player" }));
    }
}

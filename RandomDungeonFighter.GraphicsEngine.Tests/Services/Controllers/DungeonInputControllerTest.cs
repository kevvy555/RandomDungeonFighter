using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Controllers;

[TestFixture]
public sealed class DungeonInputControllerTest
{
    [TestCase(32f, 120, 36f)]
    [TestCase(200f, -120, 196f)]
    [TestCase(0.5f, 1, 4.5f)]
    [TestCase(250f, 1, 200f)]
    [TestCase(0.1f, -1, 1.2f)]
    public void ClampTileSizeAfterScroll_clamps_to_zoom_bounds(float current, int scrollDelta, float expected)
    {
        Assert.That(
            DungeonInputController.ClampTileSizeAfterScroll(current, scrollDelta),
            Is.EqualTo(expected).Within(1e-4f));
    }

    [Test]
    public void Zoom_constants_match_scene_contract()
    {
        Assert.Multiple(() =>
        {
            Assert.That(DungeonInputController.MinTileSize, Is.EqualTo(1.2f));
            Assert.That(DungeonInputController.MaxTileSize, Is.EqualTo(200f));
            Assert.That(DungeonInputController.ZoomStep, Is.EqualTo(4f));
        });
    }
}

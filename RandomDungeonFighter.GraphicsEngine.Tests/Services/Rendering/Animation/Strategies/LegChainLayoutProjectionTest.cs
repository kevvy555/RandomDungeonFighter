using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Animation.Strategies;

[TestFixture]
public sealed class LegChainLayoutProjectionTest
{
    private const float Tol = 1e-4f;

    [Test]
    public void FootToeElevationPitch_FlatOrientation_ReturnsZero()
    {
        Assert.That(LegChainLayoutProjection.FootToeElevationPitch(MathF.PI / 4f, flatOrientation: true),
            Is.EqualTo(0f).Within(Tol));
    }

    [Test]
    public void FootToeElevationPitch_ComplementsThighForeshort()
    {
        // Thigh edge-on (max foreshort) -> foot flat (zero pitch component from elevation).
        Assert.That(LegChainLayoutProjection.FootToeElevationPitch(MathF.PI / 2f, flatOrientation: false),
            Is.EqualTo(0f).Within(Tol));

        // Thigh in-plane (no foreshort) -> foot edge-on toward camera.
        Assert.That(LegChainLayoutProjection.FootToeElevationPitch(0f, flatOrientation: false),
            Is.EqualTo(MathF.PI / 2f).Within(Tol));
    }
}

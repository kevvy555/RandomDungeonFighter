using System;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering.Strategies;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Rendering.Strategies;

[TestFixture]
public sealed class BoxProjectionRendererTest
{
    private const float Tol = 1e-3f;
    private const float BaseWidth = 100f;
    private const float BaseHeight = 80f;

    [Test]
    public void ZeroPitchAndRoll_ReturnsFullTopFace_NoRevealedFaces()
    {
        var result = BoxProjectionRenderer.Compute(0f, 0f, BaseWidth, BaseHeight);

        Assert.That(result.TopFace.Width, Is.EqualTo(BaseWidth).Within(Tol));
        Assert.That(result.TopFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
        Assert.That(result.TopFace.LocalOffset, Is.EqualTo(Vector2.Zero));
        Assert.That(result.HasPitchFace, Is.False);
        Assert.That(result.HasRollFace, Is.False);
    }

    [Test]
    public void Pitch90Degrees_TopFaceCollapses_FrontFaceFullSize()
    {
        float pitch = MathHelper.PiOver2;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        Assert.That(result.TopFace.Height, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.HasPitchFace, Is.True);
        Assert.That(result.PitchRevealsFront, Is.True);
        Assert.That(result.PitchFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
        Assert.That(result.PitchFace.Width, Is.EqualTo(BaseWidth).Within(Tol));
        Assert.That(result.PitchFace.RevealFraction, Is.EqualTo(1f).Within(Tol));
    }

    [Test]
    public void NegativePitch90Degrees_RevealsBack()
    {
        float pitch = -MathHelper.PiOver2;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        Assert.That(result.HasPitchFace, Is.True);
        Assert.That(result.PitchRevealsFront, Is.False);
        Assert.That(result.PitchFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
        Assert.That(result.PitchFace.RevealFraction, Is.EqualTo(1f).Within(Tol));
    }

    [Test]
    public void Pitch45Degrees_TopAndFrontAreEqualSize()
    {
        float pitch = MathHelper.PiOver4;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float expected = BaseHeight * MathF.Cos(MathHelper.PiOver4);
        Assert.That(result.TopFace.Height, Is.EqualTo(expected).Within(Tol));
        Assert.That(result.PitchFace.Height, Is.EqualTo(expected).Within(Tol));
        Assert.That(result.PitchRevealsFront, Is.True);
    }

    [Test]
    public void Roll90Degrees_TopFaceCollapses_LeftSideFullSize()
    {
        float roll = MathHelper.PiOver2;
        var result = BoxProjectionRenderer.Compute(0f, roll, BaseWidth, BaseHeight);

        Assert.That(result.TopFace.Width, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.HasRollFace, Is.True);
        Assert.That(result.RollRevealsLeft, Is.True);
        Assert.That(result.RollFace.Width, Is.EqualTo(BaseWidth).Within(Tol));
        Assert.That(result.RollFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
        Assert.That(result.RollFace.RevealFraction, Is.EqualTo(1f).Within(Tol));
    }

    [Test]
    public void NegativeRoll90Degrees_RevealsRightSide()
    {
        float roll = -MathHelper.PiOver2;
        var result = BoxProjectionRenderer.Compute(0f, roll, BaseWidth, BaseHeight);

        Assert.That(result.HasRollFace, Is.True);
        Assert.That(result.RollRevealsLeft, Is.False);
        Assert.That(result.RollFace.Width, Is.EqualTo(BaseWidth).Within(Tol));
    }

    [Test]
    public void Pitch30Degrees_RevealFractionMatchesSine()
    {
        float pitch = MathF.PI / 6f;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float expectedFraction = MathF.Sin(pitch);
        Assert.That(result.PitchFace.RevealFraction, Is.EqualTo(expectedFraction).Within(Tol));
        Assert.That(result.PitchFace.Height, Is.EqualTo(BaseHeight * expectedFraction).Within(Tol));
    }

    [Test]
    public void CombinedPitchAndRoll_TopCompressesBothAxes()
    {
        float pitch = MathF.PI / 6f;
        float roll = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, roll, BaseWidth, BaseHeight);

        float expectedTopW = BaseWidth * MathF.Cos(roll);
        float expectedTopH = BaseHeight * MathF.Cos(pitch);

        Assert.That(result.TopFace.Width, Is.EqualTo(expectedTopW).Within(Tol));
        Assert.That(result.TopFace.Height, Is.EqualTo(expectedTopH).Within(Tol));
        Assert.That(result.HasPitchFace, Is.True);
        Assert.That(result.HasRollFace, Is.True);
    }

    [Test]
    public void CombinedPitchAndRoll_PitchFaceWidthCompressedByRoll()
    {
        float pitch = MathF.PI / 4f;
        float roll = MathF.PI / 6f;
        var result = BoxProjectionRenderer.Compute(pitch, roll, BaseWidth, BaseHeight);

        float expectedPitchW = BaseWidth * MathF.Cos(roll);
        Assert.That(result.PitchFace.Width, Is.EqualTo(expectedPitchW).Within(Tol));
    }

    [Test]
    public void CombinedPitchAndRoll_RollFaceHeightCompressedByPitch()
    {
        float pitch = MathF.PI / 6f;
        float roll = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, roll, BaseWidth, BaseHeight);

        float expectedRollH = BaseHeight * MathF.Cos(pitch);
        Assert.That(result.RollFace.Height, Is.EqualTo(expectedRollH).Within(Tol));
    }

    [Test]
    public void TopFaceOffset_ShiftsAwayFromRevealedFaces()
    {
        float pitch = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float pitchFaceH = BaseHeight * MathF.Sin(pitch);
        Assert.That(result.TopFace.LocalOffset.Y, Is.EqualTo(pitchFaceH / 2f).Within(Tol));
        Assert.That(result.TopFace.LocalOffset.X, Is.EqualTo(0f).Within(Tol));
    }

    [Test]
    public void PitchFaceOffset_IsAtForwardEdgeOfTop()
    {
        float pitch = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float topH = BaseHeight * MathF.Cos(pitch);
        Assert.That(result.PitchFace.LocalOffset.Y, Is.EqualTo(-topH / 2f).Within(Tol));
    }

    [Test]
    public void NegativePitch_FaceAppearsAtBackwardEdge()
    {
        float pitch = -MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float topH = BaseHeight * MathF.Cos(MathF.Abs(pitch));
        Assert.That(result.PitchFace.LocalOffset.Y, Is.EqualTo(topH / 2f).Within(Tol));
        Assert.That(result.TopFace.LocalOffset.Y, Is.LessThan(0f));
    }

    [Test]
    public void RollFaceOffset_IsAtSideEdgeOfTop()
    {
        float roll = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(0f, roll, BaseWidth, BaseHeight);

        float topW = BaseWidth * MathF.Cos(roll);
        Assert.That(result.RollFace.LocalOffset.X, Is.EqualTo(-topW / 2f).Within(Tol));
        Assert.That(result.TopFace.LocalOffset.X, Is.GreaterThan(0f));
    }

    [Test]
    public void PitchClampedToPiOver2()
    {
        float pitch = MathF.PI;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        Assert.That(result.PitchFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
        Assert.That(result.TopFace.Height, Is.EqualTo(0f).Within(Tol));
    }

    [Test]
    public void VerticalSourceRect_CropsFromTop()
    {
        var rect = BoxProjectionRenderer.ComputeVerticalSourceRect(200, 100, 0.5f);

        Assert.That(rect.X, Is.EqualTo(0));
        Assert.That(rect.Y, Is.EqualTo(0));
        Assert.That(rect.Width, Is.EqualTo(200));
        Assert.That(rect.Height, Is.EqualTo(50));
    }

    [Test]
    public void VerticalSourceRect_FullReveal()
    {
        var rect = BoxProjectionRenderer.ComputeVerticalSourceRect(200, 100, 1f);

        Assert.That(rect.Height, Is.EqualTo(100));
    }

    [Test]
    public void HorizontalSourceRect_FromLeftEdge()
    {
        var rect = BoxProjectionRenderer.ComputeHorizontalSourceRect(200, 100, 0.3f, fromRightEdge: false);

        Assert.That(rect.X, Is.EqualTo(0));
        Assert.That(rect.Width, Is.EqualTo(60));
        Assert.That(rect.Height, Is.EqualTo(100));
    }

    [Test]
    public void HorizontalSourceRect_FromRightEdge()
    {
        var rect = BoxProjectionRenderer.ComputeHorizontalSourceRect(200, 100, 0.3f, fromRightEdge: true);

        Assert.That(rect.X, Is.EqualTo(140));
        Assert.That(rect.Width, Is.EqualTo(60));
        Assert.That(rect.Height, Is.EqualTo(100));
    }

    [Test]
    public void SmallPitch_RevealFractionIsProportional()
    {
        float pitch = 0.1f;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        Assert.That(result.HasPitchFace, Is.True);
        Assert.That(result.PitchFace.RevealFraction, Is.EqualTo(MathF.Sin(pitch)).Within(Tol));
        Assert.That(result.PitchFace.Height, Is.LessThan(10f));
    }

    [Test]
    public void TopFaceRevealFraction_AlwaysOne()
    {
        var result = BoxProjectionRenderer.Compute(MathF.PI / 3f, MathF.PI / 5f, BaseWidth, BaseHeight);
        Assert.That(result.TopFace.RevealFraction, Is.EqualTo(1f));
    }
}

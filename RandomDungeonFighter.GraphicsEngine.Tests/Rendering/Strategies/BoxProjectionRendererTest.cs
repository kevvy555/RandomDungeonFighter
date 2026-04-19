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
    public void Pitch90Degrees_TopFaceStaysFullSize_FrontFaceFullSize()
    {
        float pitch = MathHelper.PiOver2;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        Assert.That(result.TopFace.Width, Is.EqualTo(BaseWidth).Within(Tol));
        Assert.That(result.TopFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
        Assert.That(result.TopFace.LocalOffset, Is.EqualTo(Vector2.Zero));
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
    public void Pitch45Degrees_TopStaysFullSize_FrontSizedBySine()
    {
        float pitch = MathHelper.PiOver4;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        Assert.That(result.TopFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
        float expectedPitchH = BaseHeight * MathF.Sin(MathHelper.PiOver4);
        Assert.That(result.PitchFace.Height, Is.EqualTo(expectedPitchH).Within(Tol));
        Assert.That(result.PitchRevealsFront, Is.True);
    }

    [Test]
    public void Roll90Degrees_TopFaceStaysFullSize_LeftSideFullSize()
    {
        float roll = MathHelper.PiOver2;
        var result = BoxProjectionRenderer.Compute(0f, roll, BaseWidth, BaseHeight);

        Assert.That(result.TopFace.Width, Is.EqualTo(BaseWidth).Within(Tol));
        Assert.That(result.TopFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
        Assert.That(result.TopFace.LocalOffset, Is.EqualTo(Vector2.Zero));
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
    public void CombinedPitchAndRoll_TopStaysFullSize_BothFacesRevealed()
    {
        float pitch = MathF.PI / 6f;
        float roll = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, roll, BaseWidth, BaseHeight);

        Assert.That(result.TopFace.Width, Is.EqualTo(BaseWidth).Within(Tol));
        Assert.That(result.TopFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
        Assert.That(result.TopFace.LocalOffset, Is.EqualTo(Vector2.Zero));
        Assert.That(result.HasPitchFace, Is.True);
        Assert.That(result.HasRollFace, Is.True);
    }

    [Test]
    public void CombinedPitchAndRoll_PitchFaceWidthIsFullBaseWidth()
    {
        float pitch = MathF.PI / 4f;
        float roll = MathF.PI / 6f;
        var result = BoxProjectionRenderer.Compute(pitch, roll, BaseWidth, BaseHeight);

        Assert.That(result.PitchFace.Width, Is.EqualTo(BaseWidth).Within(Tol));
    }

    [Test]
    public void CombinedPitchAndRoll_RollFaceHeightIsFullBaseHeight()
    {
        float pitch = MathF.PI / 6f;
        float roll = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, roll, BaseWidth, BaseHeight);

        Assert.That(result.RollFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
    }

    [Test]
    public void TopFaceOffset_AlwaysZero()
    {
        float pitch = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        Assert.That(result.TopFace.LocalOffset, Is.EqualTo(Vector2.Zero));
    }

    [Test]
    public void PitchFaceOffset_InnerEdgeAnchoredAtForwardEdge()
    {
        float pitch = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float pitchFaceH = BaseHeight * MathF.Sin(pitch);
        float expectedY = -BaseHeight / 2f + pitchFaceH / 2f;
        Assert.That(result.PitchFace.LocalOffset.Y, Is.EqualTo(expectedY).Within(Tol));
        Assert.That(result.PitchFace.LocalOffset.X, Is.EqualTo(0f).Within(Tol));
    }

    [Test]
    public void NegativePitch_FaceInnerEdgeAnchoredAtBackwardEdge()
    {
        float pitch = -MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float pitchFaceH = BaseHeight * MathF.Sin(MathF.Abs(pitch));
        float expectedY = BaseHeight / 2f - pitchFaceH / 2f;
        Assert.That(result.PitchFace.LocalOffset.Y, Is.EqualTo(expectedY).Within(Tol));
        Assert.That(result.TopFace.LocalOffset, Is.EqualTo(Vector2.Zero));
    }

    [Test]
    public void RollFaceOffset_InnerEdgeAnchoredAtSideEdge()
    {
        float roll = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(0f, roll, BaseWidth, BaseHeight);

        float rollFaceW = BaseWidth * MathF.Sin(roll);
        float expectedX = -BaseWidth / 2f + rollFaceW / 2f;
        Assert.That(result.RollFace.LocalOffset.X, Is.EqualTo(expectedX).Within(Tol));
        Assert.That(result.RollFace.LocalOffset.Y, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.TopFace.LocalOffset, Is.EqualTo(Vector2.Zero));
    }

    [Test]
    public void PitchClampedToPiOver2()
    {
        float pitch = MathF.PI;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        Assert.That(result.PitchFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
        Assert.That(result.TopFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
        Assert.That(result.TopFace.LocalOffset, Is.EqualTo(Vector2.Zero));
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

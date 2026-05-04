using System;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering.Strategies;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Strategies;

[TestFixture]
public sealed class BoxProjectionRendererTest
{
    private const float Tol = 1e-3f;
    private const float BaseWidth = 100f;
    private const float BaseHeight = 80f;
    private static readonly float OF = BoxProjectionRenderer.OverlapFraction;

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
    public void Pitch90Degrees_TopClippedByOverlap_FrontFaceFullSize()
    {
        float pitch = MathHelper.PiOver2;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float pitchSlide = BaseHeight * (1f - OF);
        Assert.That(result.TopFace.Width, Is.EqualTo(BaseWidth).Within(Tol));
        Assert.That(result.TopFace.Height, Is.EqualTo(BaseHeight - pitchSlide).Within(Tol));
        Assert.That(result.TopFace.LocalOffset.Y, Is.EqualTo(pitchSlide / 2f).Within(Tol));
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
    public void Pitch45Degrees_TopSlidesAndClips_FrontSizedBySine()
    {
        float pitch = MathHelper.PiOver4;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float pitchFaceH = BaseHeight * MathF.Sin(pitch);
        float pitchSlide = pitchFaceH * (1f - OF);
        Assert.That(result.TopFace.Height, Is.EqualTo(BaseHeight - pitchSlide).Within(Tol));
        Assert.That(result.TopFace.LocalOffset.Y, Is.EqualTo(pitchSlide / 2f).Within(Tol));
        Assert.That(result.PitchFace.Height, Is.EqualTo(pitchFaceH).Within(Tol));
        Assert.That(result.PitchRevealsFront, Is.True);
    }

    [Test]
    public void Roll90Degrees_TopClippedByOverlap_LeftSideFullSize()
    {
        float roll = MathHelper.PiOver2;
        var result = BoxProjectionRenderer.Compute(0f, roll, BaseWidth, BaseHeight);

        float rollSlide = BaseWidth * (1f - OF);
        Assert.That(result.TopFace.Width, Is.EqualTo(BaseWidth - rollSlide).Within(Tol));
        Assert.That(result.TopFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
        Assert.That(result.TopFace.LocalOffset.X, Is.EqualTo(rollSlide / 2f).Within(Tol));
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
    public void CombinedPitchAndRoll_TopSlidesOnBothAxes()
    {
        float pitch = MathF.PI / 6f;
        float roll = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, roll, BaseWidth, BaseHeight);

        float pitchSlide = BaseHeight * MathF.Sin(pitch) * (1f - OF);
        float rollSlide = BaseWidth * MathF.Sin(roll) * (1f - OF);

        Assert.That(result.TopFace.Width, Is.EqualTo(BaseWidth - rollSlide).Within(Tol));
        Assert.That(result.TopFace.Height, Is.EqualTo(BaseHeight - pitchSlide).Within(Tol));
        Assert.That(result.TopFace.LocalOffset.Y, Is.EqualTo(pitchSlide / 2f).Within(Tol));
        Assert.That(result.TopFace.LocalOffset.X, Is.EqualTo(rollSlide / 2f).Within(Tol));
        Assert.That(result.HasPitchFace, Is.True);
        Assert.That(result.HasRollFace, Is.True);
    }

    [Test]
    public void CombinedPitchAndRoll_PitchFaceWidthUsesRamp()
    {
        float pitch = MathF.PI / 4f;
        float roll = MathF.PI / 6f;
        var result = BoxProjectionRenderer.Compute(pitch, roll, BaseWidth, BaseHeight);

        float expectedScale = BoxProjectionRenderer.ComputeFaceWidthScale(MathF.Sin(pitch));
        Assert.That(result.PitchFace.Width, Is.EqualTo(BaseWidth * expectedScale).Within(Tol));
    }

    [Test]
    public void CombinedPitchAndRoll_RollFaceHeightUsesRamp()
    {
        float pitch = MathF.PI / 6f;
        float roll = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, roll, BaseWidth, BaseHeight);

        float expectedScale = BoxProjectionRenderer.ComputeFaceWidthScale(MathF.Sin(roll));
        Assert.That(result.RollFace.Height, Is.EqualTo(BaseHeight * expectedScale).Within(Tol));
    }

    [Test]
    public void TopFaceOffset_SlidesByPitchAmount()
    {
        float pitch = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float pitchSlide = BaseHeight * MathF.Sin(pitch) * (1f - OF);
        Assert.That(result.TopFace.LocalOffset.Y, Is.EqualTo(pitchSlide / 2f).Within(Tol));
        Assert.That(result.TopFace.LocalOffset.X, Is.EqualTo(0f).Within(Tol));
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
    public void NegativePitch_FaceAnchoredAtBackwardEdge_TopSlidesForward()
    {
        float pitch = -MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float pitchFaceH = BaseHeight * MathF.Sin(MathF.Abs(pitch));
        float expectedFaceY = BaseHeight / 2f - pitchFaceH / 2f;
        Assert.That(result.PitchFace.LocalOffset.Y, Is.EqualTo(expectedFaceY).Within(Tol));

        float pitchSlide = pitchFaceH * (1f - OF);
        Assert.That(result.TopFace.LocalOffset.Y, Is.EqualTo(-pitchSlide / 2f).Within(Tol));
    }

    [Test]
    public void RollFaceOffset_InnerEdgeAnchoredAtSideEdge_TopSlidesAway()
    {
        float roll = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(0f, roll, BaseWidth, BaseHeight);

        float rollFaceW = BaseWidth * MathF.Sin(roll);
        float expectedX = -BaseWidth / 2f + rollFaceW / 2f;
        Assert.That(result.RollFace.LocalOffset.X, Is.EqualTo(expectedX).Within(Tol));
        Assert.That(result.RollFace.LocalOffset.Y, Is.EqualTo(0f).Within(Tol));

        float rollSlide = rollFaceW * (1f - OF);
        Assert.That(result.TopFace.LocalOffset.X, Is.EqualTo(rollSlide / 2f).Within(Tol));
    }

    [Test]
    public void PitchClampedToPiOver2()
    {
        float pitch = MathF.PI;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float pitchSlide = BaseHeight * (1f - OF);
        Assert.That(result.PitchFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
        Assert.That(result.TopFace.Height, Is.EqualTo(BaseHeight - pitchSlide).Within(Tol));
        Assert.That(result.TopFace.LocalOffset.Y, Is.EqualTo(pitchSlide / 2f).Within(Tol));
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

    [Test]
    public void TopCrop_PositivePitch_CropFromBottom()
    {
        float pitch = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float expectedFraction = MathF.Sin(pitch) * (1f - OF);
        Assert.That(result.TopCrop.HeightCropFraction, Is.EqualTo(expectedFraction).Within(Tol));
        Assert.That(result.TopCrop.CropFromBottom, Is.True);
        Assert.That(result.TopCrop.WidthCropFraction, Is.EqualTo(0f));
    }

    [Test]
    public void TopCrop_NegativePitch_CropFromTop()
    {
        float pitch = -MathF.PI / 6f;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float expectedFraction = MathF.Sin(MathF.Abs(pitch)) * (1f - OF);
        Assert.That(result.TopCrop.HeightCropFraction, Is.EqualTo(expectedFraction).Within(Tol));
        Assert.That(result.TopCrop.CropFromBottom, Is.False);
    }

    [Test]
    public void TopCrop_PositiveRoll_CropFromRight()
    {
        float roll = MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(0f, roll, BaseWidth, BaseHeight);

        float expectedFraction = MathF.Sin(roll) * (1f - OF);
        Assert.That(result.TopCrop.WidthCropFraction, Is.EqualTo(expectedFraction).Within(Tol));
        Assert.That(result.TopCrop.CropFromRight, Is.True);
        Assert.That(result.TopCrop.HeightCropFraction, Is.EqualTo(0f));
    }

    [Test]
    public void TopCrop_NoCrop_WhenZeroAngles()
    {
        var result = BoxProjectionRenderer.Compute(0f, 0f, BaseWidth, BaseHeight);

        Assert.That(result.TopCrop.HeightCropFraction, Is.EqualTo(0f));
        Assert.That(result.TopCrop.WidthCropFraction, Is.EqualTo(0f));
    }

    [Test]
    public void ComputeTopSourceRect_NoCrop_ReturnsNull()
    {
        var crop = new BoxProjectionRenderer.TopFaceCrop(0f, true, 0f, true);
        var rect = BoxProjectionRenderer.ComputeTopSourceRect(crop, 200, 100, false);

        Assert.That(rect, Is.Null);
    }

    [Test]
    public void ComputeTopSourceRect_CropBottom_KeepsTopPortion()
    {
        var crop = new BoxProjectionRenderer.TopFaceCrop(0.3f, CropFromBottom: true, 0f, false);
        var rect = BoxProjectionRenderer.ComputeTopSourceRect(crop, 200, 100, false);

        Assert.That(rect, Is.Not.Null);
        Assert.That(rect!.Value.X, Is.EqualTo(0));
        Assert.That(rect.Value.Y, Is.EqualTo(0));
        Assert.That(rect.Value.Width, Is.EqualTo(200));
        Assert.That(rect.Value.Height, Is.EqualTo(70));
    }

    [Test]
    public void ComputeTopSourceRect_CropTop_KeepsBottomPortion()
    {
        var crop = new BoxProjectionRenderer.TopFaceCrop(0.3f, CropFromBottom: false, 0f, false);
        var rect = BoxProjectionRenderer.ComputeTopSourceRect(crop, 200, 100, false);

        Assert.That(rect, Is.Not.Null);
        Assert.That(rect!.Value.X, Is.EqualTo(0));
        Assert.That(rect.Value.Y, Is.EqualTo(30));
        Assert.That(rect.Value.Width, Is.EqualTo(200));
        Assert.That(rect.Value.Height, Is.EqualTo(70));
    }

    [Test]
    public void ComputeTopSourceRect_CropRight_KeepsLeftPortion()
    {
        var crop = new BoxProjectionRenderer.TopFaceCrop(0f, true, 0.4f, CropFromRight: true);
        var rect = BoxProjectionRenderer.ComputeTopSourceRect(crop, 200, 100, flipHorizontal: false);

        Assert.That(rect, Is.Not.Null);
        Assert.That(rect!.Value.X, Is.EqualTo(0));
        Assert.That(rect.Value.Width, Is.EqualTo(120));
    }

    [Test]
    public void ComputeTopSourceRect_FlipH_InvertsCropDirection()
    {
        var crop = new BoxProjectionRenderer.TopFaceCrop(0f, true, 0.4f, CropFromRight: true);
        var rect = BoxProjectionRenderer.ComputeTopSourceRect(crop, 200, 100, flipHorizontal: true);

        Assert.That(rect, Is.Not.Null);
        Assert.That(rect!.Value.X, Is.EqualTo(80));
        Assert.That(rect.Value.Width, Is.EqualTo(120));
    }

    [Test]
    public void FaceWidthScale_ZeroReveal_ReturnsMinFraction()
    {
        float scale = BoxProjectionRenderer.ComputeFaceWidthScale(0f);
        Assert.That(scale, Is.EqualTo(BoxProjectionRenderer.FaceMinWidthFraction).Within(Tol));
    }

    [Test]
    public void FaceWidthScale_AtThreshold_ReturnsOne()
    {
        float scale = BoxProjectionRenderer.ComputeFaceWidthScale(BoxProjectionRenderer.FaceFullWidthThreshold);
        Assert.That(scale, Is.EqualTo(1f).Within(Tol));
    }

    [Test]
    public void FaceWidthScale_AboveThreshold_ReturnsOne()
    {
        float scale = BoxProjectionRenderer.ComputeFaceWidthScale(0.5f);
        Assert.That(scale, Is.EqualTo(1f).Within(Tol));
    }

    [Test]
    public void FaceWidthScale_HalfThreshold_EasesIn()
    {
        float halfT = BoxProjectionRenderer.FaceFullWidthThreshold / 2f;
        float scale = BoxProjectionRenderer.ComputeFaceWidthScale(halfT);

        float t = 0.5f;
        float expected = BoxProjectionRenderer.FaceMinWidthFraction
            + (1f - BoxProjectionRenderer.FaceMinWidthFraction) * t * t;
        Assert.That(scale, Is.EqualTo(expected).Within(Tol));
        Assert.That(scale, Is.LessThan(1f));
        Assert.That(scale, Is.GreaterThan(BoxProjectionRenderer.FaceMinWidthFraction));
    }

    [Test]
    public void SmallPitch_FaceWidthIsRamped()
    {
        float pitch = 0.05f;
        var result = BoxProjectionRenderer.Compute(pitch, 0f, BaseWidth, BaseHeight);

        float reveal = MathF.Sin(pitch);
        float expectedScale = BoxProjectionRenderer.ComputeFaceWidthScale(reveal);
        Assert.That(result.PitchFace.Width, Is.EqualTo(BaseWidth * expectedScale).Within(Tol));
        Assert.That(result.PitchFace.Width, Is.LessThan(BaseWidth));
    }

    [Test]
    public void RollClampedToPiOver2()
    {
        float roll = MathF.PI;
        var result = BoxProjectionRenderer.Compute(0f, roll, BaseWidth, BaseHeight);

        float rollSlide = BaseWidth * (1f - OF);
        Assert.That(result.RollFace.Width, Is.EqualTo(BaseWidth).Within(Tol));
        Assert.That(result.TopFace.Width, Is.EqualTo(BaseWidth - rollSlide).Within(Tol));
        Assert.That(result.TopFace.LocalOffset.X, Is.EqualTo(rollSlide / 2f).Within(Tol));
    }

    [Test]
    public void AnglesBelowThreshold_NoRevealedFaces()
    {
        float tiny = 0.0005f;
        var result = BoxProjectionRenderer.Compute(tiny, tiny, BaseWidth, BaseHeight);

        Assert.That(result.HasPitchFace, Is.False);
        Assert.That(result.HasRollFace, Is.False);
        Assert.That(result.TopFace.Width, Is.EqualTo(BaseWidth).Within(Tol));
        Assert.That(result.TopFace.Height, Is.EqualTo(BaseHeight).Within(Tol));
    }

    [Test]
    public void NegativeRoll_RollFaceAnchoredAtOuterEdge_TopSlidesLeft()
    {
        float roll = -MathF.PI / 4f;
        var result = BoxProjectionRenderer.Compute(0f, roll, BaseWidth, BaseHeight);

        float rollFaceW = BaseWidth * MathF.Sin(MathF.Abs(roll));
        float expectedFaceX = BaseWidth / 2f - rollFaceW / 2f;
        Assert.That(result.RollFace.LocalOffset.X, Is.EqualTo(expectedFaceX).Within(Tol));

        float rollSlide = rollFaceW * (1f - OF);
        Assert.That(result.TopFace.LocalOffset.X, Is.EqualTo(-rollSlide / 2f).Within(Tol));
    }

    [Test]
    public void TopCrop_NegativeRoll_CropFromLeft()
    {
        float roll = -MathF.PI / 6f;
        var result = BoxProjectionRenderer.Compute(0f, roll, BaseWidth, BaseHeight);

        float expectedFraction = MathF.Sin(MathF.Abs(roll)) * (1f - OF);
        Assert.That(result.TopCrop.WidthCropFraction, Is.EqualTo(expectedFraction).Within(Tol));
        Assert.That(result.TopCrop.CropFromRight, Is.False);
        Assert.That(result.TopCrop.HeightCropFraction, Is.EqualTo(0f));
    }

    [Test]
    public void ComputeTopSourceRect_CropLeft_KeepsRightPortion()
    {
        var crop = new BoxProjectionRenderer.TopFaceCrop(0f, true, 0.25f, CropFromRight: false);
        var rect = BoxProjectionRenderer.ComputeTopSourceRect(crop, 200, 100, flipHorizontal: false);

        Assert.That(rect, Is.Not.Null);
        Assert.That(rect!.Value.X, Is.EqualTo(50));
        Assert.That(rect.Value.Width, Is.EqualTo(150));
    }

    [Test]
    public void ComputeTopSourceRect_CropsBothWidthAndHeight()
    {
        var crop = new BoxProjectionRenderer.TopFaceCrop(0.2f, CropFromBottom: true, 0.25f, CropFromRight: true);
        var rect = BoxProjectionRenderer.ComputeTopSourceRect(crop, 200, 100, flipHorizontal: false);

        Assert.That(rect, Is.Not.Null);
        Assert.That(rect!.Value.X, Is.EqualTo(0));
        Assert.That(rect.Value.Y, Is.EqualTo(0));
        Assert.That(rect.Value.Width, Is.EqualTo(150));
        Assert.That(rect.Value.Height, Is.EqualTo(80));
    }

    [Test]
    public void VerticalSourceRect_RevealZero_ReturnsMinimumOnePixelHeight()
    {
        var rect = BoxProjectionRenderer.ComputeVerticalSourceRect(200, 100, 0f);

        Assert.That(rect.Height, Is.EqualTo(1));
        Assert.That(rect.Width, Is.EqualTo(200));
    }

    [Test]
    public void HorizontalSourceRect_RevealZero_ReturnsMinimumOnePixelWidth()
    {
        var rectL = BoxProjectionRenderer.ComputeHorizontalSourceRect(200, 100, 0f, fromRightEdge: false);
        var rectR = BoxProjectionRenderer.ComputeHorizontalSourceRect(200, 100, 0f, fromRightEdge: true);

        Assert.That(rectL.Width, Is.EqualTo(1));
        Assert.That(rectL.X, Is.EqualTo(0));
        Assert.That(rectR.Width, Is.EqualTo(1));
        Assert.That(rectR.X, Is.EqualTo(199));
    }

    [Test]
    public void ComputeFaceWidthScale_NegativeReveal_UsesZeroEasePoint()
    {
        float scale = BoxProjectionRenderer.ComputeFaceWidthScale(-0.5f);
        Assert.That(scale, Is.EqualTo(BoxProjectionRenderer.FaceMinWidthFraction).Within(Tol));
    }
}

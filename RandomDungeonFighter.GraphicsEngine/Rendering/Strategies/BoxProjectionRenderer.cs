using System;
using Microsoft.Xna.Framework;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Strategies;

/// <summary>
/// Computes the geometry for a "3D box" projection of a body part viewed from above.
/// As the part tilts on the pitch axis (forward/backward) or roll axis (left/right),
/// adjacent face textures are progressively revealed at the edge of the top face.
/// The top face slides away from the revealing face and is cropped on its trailing
/// edge, so it progressively shrinks. The amount of overlap between the revealed
/// face and the receding top face is controlled by <see cref="OverlapFraction"/>.
///
/// The result contains dimension, offset, crop, and source-rect fraction data for
/// up to three simultaneously visible faces (top, pitch face, roll face). The caller
/// is responsible for selecting the correct textures and issuing SpriteBatch draws.
///
/// Designed to be reusable for any body part (head, torso, etc.).
/// </summary>
internal static class BoxProjectionRenderer
{
    /// <summary>
    /// Controls how much the revealed face overlaps the receding top face.
    /// 0 = flush (top slides 1:1 with face growth, no overlap).
    /// 1 = full overlap (top does not slide at all).
    /// Tune this value to get the best visual result.
    /// </summary>
    internal const float OverlapFraction = 0.75f;

    /// <summary>
    /// Minimum width scale for a newly revealed face (as a fraction of full width).
    /// At the very start of the reveal the face is this fraction of the base dimension.
    /// </summary>
    internal const float FaceMinWidthFraction = 0.15f;

    /// <summary>
    /// Reveal fraction at which the face reaches full width.
    /// Between 0 and this threshold the width ramps from <see cref="FaceMinWidthFraction"/> to 1.0
    /// using a quadratic ease-in curve. Above this threshold the face is always full width.
    /// </summary>
    internal const float FaceFullWidthThreshold = 0.25f;

    /// <summary>
    /// Projection data for a single face of the box.
    /// </summary>
    internal readonly record struct FaceProjection(
        float Width,
        float Height,
        Vector2 LocalOffset,
        float RevealFraction);

    /// <summary>
    /// Describes how the top face texture should be cropped (source-rect)
    /// as it slides away from revealed faces.
    /// Fractions are in [0, 1] representing how much of each axis to remove.
    /// Directions are in local space (caller must account for sprite flips).
    /// </summary>
    internal readonly record struct TopFaceCrop(
        float HeightCropFraction,
        bool CropFromBottom,
        float WidthCropFraction,
        bool CropFromRight);

    /// <summary>
    /// Complete projection result for a box-projected body part.
    /// </summary>
    internal readonly struct ProjectionResult
    {
        public required FaceProjection TopFace { get; init; }

        /// <summary>Source-rect crop data for the top face texture.</summary>
        public TopFaceCrop TopCrop { get; init; }

        public FaceProjection PitchFace { get; init; }
        public bool HasPitchFace { get; init; }

        /// <summary>True when pitch > 0 (backward tilt) revealing the front/face texture.
        /// False when pitch &lt; 0 (forward tilt) revealing the back texture.</summary>
        public bool PitchRevealsFront { get; init; }

        public FaceProjection RollFace { get; init; }
        public bool HasRollFace { get; init; }

        /// <summary>True when the roll reveals the left-side texture.
        /// False when the roll reveals the right-side texture.</summary>
        public bool RollRevealsLeft { get; init; }
    }

    private const float AngleThreshold = 0.001f;

    /// <summary>
    /// Computes a width scale factor for a revealed face based on its reveal fraction.
    /// Uses a quadratic ease-in: starts at <see cref="FaceMinWidthFraction"/> and
    /// reaches 1.0 at <see cref="FaceFullWidthThreshold"/>.
    /// </summary>
    internal static float ComputeFaceWidthScale(float revealFraction)
    {
        if (revealFraction >= FaceFullWidthThreshold)
            return 1f;

        float t = Math.Clamp(revealFraction / FaceFullWidthThreshold, 0f, 1f);
        float eased = t * t;
        return FaceMinWidthFraction + (1f - FaceMinWidthFraction) * eased;
    }

    /// <summary>
    /// Computes the box projection for the given tilt angles and base dimensions.
    /// </summary>
    /// <param name="pitch">Pitch angle in radians. Positive = backward tilt (front/face revealed).
    /// Negative = forward tilt (back revealed). Clamped to [-PI/2, PI/2].</param>
    /// <param name="roll">Roll angle in radians. Positive = clockwise tilt (left side revealed).
    /// Negative = counter-clockwise tilt (right side revealed). Clamped to [-PI/2, PI/2].</param>
    /// <param name="baseWidth">Unscaled width of the part in pixels.</param>
    /// <param name="baseHeight">Unscaled height of the part in pixels.</param>
    public static ProjectionResult Compute(float pitch, float roll, float baseWidth, float baseHeight)
    {
        pitch = Math.Clamp(pitch, -MathHelper.PiOver2, MathHelper.PiOver2);
        roll = Math.Clamp(roll, -MathHelper.PiOver2, MathHelper.PiOver2);

        float absPitch = MathF.Abs(pitch);
        float absRoll = MathF.Abs(roll);

        float sinPitch = MathF.Sin(absPitch);
        float sinRoll = MathF.Sin(absRoll);

        bool hasPitch = absPitch > AngleThreshold;
        bool hasRoll = absRoll > AngleThreshold;

        float pitchFaceH = hasPitch ? baseHeight * sinPitch : 0f;
        float pitchWidthScale = hasPitch ? ComputeFaceWidthScale(sinPitch) : 0f;
        float pitchFaceW = hasPitch ? baseWidth * pitchWidthScale : 0f;

        float rollFaceW = hasRoll ? baseWidth * sinRoll : 0f;
        float rollHeightScale = hasRoll ? ComputeFaceWidthScale(sinRoll) : 0f;
        float rollFaceH = hasRoll ? baseHeight * rollHeightScale : 0f;

        // Top face slides away from the revealing face. The slide amount is
        // controlled by OverlapFraction: 0 = flush (1:1), 1 = no slide.
        float pitchSlide = hasPitch ? pitchFaceH * (1f - OverlapFraction) : 0f;
        float rollSlide = hasRoll ? rollFaceW * (1f - OverlapFraction) : 0f;

        float topVisibleH = Math.Max(baseHeight - pitchSlide, 0f);
        float topVisibleW = Math.Max(baseWidth - rollSlide, 0f);

        // Top offset: center of the clipped visible portion.
        // Pitch > 0 (backward tilt): top slides backward (+Y).
        // Roll > 0 (left revealed): top slides right (+X).
        float topOffsetY = hasPitch ? (pitch > 0 ? 1f : -1f) * pitchSlide / 2f : 0f;
        float topOffsetX = hasRoll ? (roll > 0 ? 1f : -1f) * rollSlide / 2f : 0f;
        var topOffset = new Vector2(topOffsetX, topOffsetY);

        // Crop info for the top face source rect (local-space directions).
        var topCrop = new TopFaceCrop(
            HeightCropFraction: hasPitch ? Math.Clamp(pitchSlide / baseHeight, 0f, 1f) : 0f,
            CropFromBottom: pitch > 0,
            WidthCropFraction: hasRoll ? Math.Clamp(rollSlide / baseWidth, 0f, 1f) : 0f,
            CropFromRight: roll > 0);

        // Pitch face: inner edge anchored at the forward/backward edge of the
        // *original* head boundary, growing inward (overlapping the top).
        float pitchSign = pitch > 0 ? -1f : 1f;
        var pitchFaceOffset = hasPitch
            ? new Vector2(0f, pitchSign * (baseHeight / 2f - pitchFaceH / 2f))
            : Vector2.Zero;

        // Roll face: inner edge anchored at the left/right edge of the
        // *original* head boundary, growing inward (overlapping the top).
        float rollSignVal = roll > 0 ? -1f : 1f;
        var rollFaceOffset = hasRoll
            ? new Vector2(rollSignVal * (baseWidth / 2f - rollFaceW / 2f), 0f)
            : Vector2.Zero;

        return new ProjectionResult
        {
            TopFace = new FaceProjection(topVisibleW, topVisibleH, topOffset, 1f),
            TopCrop = topCrop,

            HasPitchFace = hasPitch,
            PitchRevealsFront = pitch > 0,
            PitchFace = new FaceProjection(pitchFaceW, pitchFaceH, pitchFaceOffset, sinPitch),

            HasRollFace = hasRoll,
            RollRevealsLeft = roll > 0,
            RollFace = new FaceProjection(rollFaceW, rollFaceH, rollFaceOffset, sinRoll),
        };
    }

    /// <summary>
    /// Computes the source rectangle for the top face based on crop data.
    /// Returns null when no cropping is needed.
    /// </summary>
    /// <param name="crop">Crop data from <see cref="ProjectionResult.TopCrop"/>.</param>
    /// <param name="textureWidth">Full texture width in pixels.</param>
    /// <param name="textureHeight">Full texture height in pixels.</param>
    /// <param name="flipHorizontal">True when the sprite is drawn with
    /// <see cref="Microsoft.Xna.Framework.Graphics.SpriteEffects.FlipHorizontally"/>,
    /// which inverts the left/right crop direction in texture space.</param>
    public static Rectangle? ComputeTopSourceRect(TopFaceCrop crop, int textureWidth, int textureHeight,
        bool flipHorizontal)
    {
        if (crop.HeightCropFraction <= 0f && crop.WidthCropFraction <= 0f)
            return null;

        int cropH = (int)(textureHeight * Math.Clamp(crop.HeightCropFraction, 0f, 1f));
        int cropW = (int)(textureWidth * Math.Clamp(crop.WidthCropFraction, 0f, 1f));

        // Vertical: no flip affects Y, so local bottom = texture bottom.
        int srcY = crop.CropFromBottom ? 0 : cropH;

        // Horizontal: FlipHorizontally inverts left/right in texture space.
        bool textureCropRight = flipHorizontal ? !crop.CropFromRight : crop.CropFromRight;
        int srcX = textureCropRight ? 0 : cropW;

        int srcW = Math.Max(1, textureWidth - cropW);
        int srcH = Math.Max(1, textureHeight - cropH);

        return new Rectangle(srcX, srcY, srcW, srcH);
    }

    /// <summary>
    /// Computes the source rectangle for a vertically-revealed face (pitch face).
    /// Crops from the top of the texture downward as the reveal fraction increases.
    /// </summary>
    /// <param name="textureWidth">Full texture width.</param>
    /// <param name="textureHeight">Full texture height.</param>
    /// <param name="revealFraction">0-1 fraction of texture to show.</param>
    public static Rectangle ComputeVerticalSourceRect(int textureWidth, int textureHeight, float revealFraction)
    {
        int cropH = Math.Max(1, (int)(textureHeight * Math.Clamp(revealFraction, 0f, 1f)));
        return new Rectangle(0, 0, textureWidth, cropH);
    }

    /// <summary>
    /// Computes the source rectangle for a horizontally-revealed face (roll face).
    /// Crops from the inner edge (adjacent to the top face) outward.
    /// </summary>
    /// <param name="textureWidth">Full texture width.</param>
    /// <param name="textureHeight">Full texture height.</param>
    /// <param name="revealFraction">0-1 fraction of texture to show.</param>
    /// <param name="fromRightEdge">True to crop from the right edge (left-side face);
    /// false to crop from the left edge (right-side face).</param>
    public static Rectangle ComputeHorizontalSourceRect(int textureWidth, int textureHeight,
        float revealFraction, bool fromRightEdge)
    {
        int cropW = Math.Max(1, (int)(textureWidth * Math.Clamp(revealFraction, 0f, 1f)));
        int x = fromRightEdge ? textureWidth - cropW : 0;
        return new Rectangle(x, 0, cropW, textureHeight);
    }
}

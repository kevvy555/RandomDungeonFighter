using System;
using Microsoft.Xna.Framework;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Strategies;

/// <summary>
/// Computes the geometry for a "3D box" projection of a body part viewed from above.
/// The top face remains static (full size, no offset). As the part tilts on the pitch
/// axis (forward/backward) or roll axis (left/right), adjacent face textures are
/// progressively revealed, anchored at the edge of the static top face and growing
/// inward to overlap it.
///
/// The result contains dimension, offset, and source-rect fraction data for up to
/// three simultaneously visible faces (top, pitch face, roll face). The caller
/// is responsible for selecting the correct textures and issuing SpriteBatch draws.
///
/// Designed to be reusable for any body part (head, torso, etc.).
/// </summary>
internal static class BoxProjectionRenderer
{
    /// <summary>
    /// Projection data for a single face of the box.
    /// </summary>
    internal readonly record struct FaceProjection(
        float Width,
        float Height,
        Vector2 LocalOffset,
        float RevealFraction);

    /// <summary>
    /// Complete projection result for a box-projected body part.
    /// </summary>
    internal readonly struct ProjectionResult
    {
        public required FaceProjection TopFace { get; init; }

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

        // Top face is always full size at (0, 0) -- no squash, no shift.
        float topW = baseWidth;
        float topH = baseHeight;

        float pitchFaceH = hasPitch ? baseHeight * sinPitch : 0f;
        float pitchFaceW = hasPitch ? baseWidth : 0f;

        float rollFaceW = hasRoll ? baseWidth * sinRoll : 0f;
        float rollFaceH = hasRoll ? baseHeight : 0f;

        // Pitch face: inner edge anchored at the forward/backward edge of the
        // static top face, growing inward (overlapping the top).
        // Pitch > 0 (backward tilt, front revealed): face at forward edge (negative Y),
        //   center Y = -baseHeight/2 + pitchFaceH/2.
        // Pitch < 0 (forward tilt, back revealed): face at backward edge (positive Y),
        //   center Y = +baseHeight/2 - pitchFaceH/2.
        float pitchSign = pitch > 0 ? -1f : 1f;
        var pitchFaceOffset = hasPitch
            ? new Vector2(0f, pitchSign * (baseHeight / 2f - pitchFaceH / 2f))
            : Vector2.Zero;

        // Roll face: inner edge anchored at the left/right edge of the static top
        // face, growing inward (overlapping the top).
        // Roll > 0 (left revealed): face at left edge (negative X),
        //   center X = -baseWidth/2 + rollFaceW/2.
        // Roll < 0 (right revealed): face at right edge (positive X),
        //   center X = +baseWidth/2 - rollFaceW/2.
        float rollSignVal = roll > 0 ? -1f : 1f;
        var rollFaceOffset = hasRoll
            ? new Vector2(rollSignVal * (baseWidth / 2f - rollFaceW / 2f), 0f)
            : Vector2.Zero;

        return new ProjectionResult
        {
            TopFace = new FaceProjection(topW, topH, Vector2.Zero, 1f),

            HasPitchFace = hasPitch,
            PitchRevealsFront = pitch > 0,
            PitchFace = new FaceProjection(pitchFaceW, pitchFaceH, pitchFaceOffset, sinPitch),

            HasRollFace = hasRoll,
            RollRevealsLeft = roll > 0,
            RollFace = new FaceProjection(rollFaceW, rollFaceH, rollFaceOffset, sinRoll),
        };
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

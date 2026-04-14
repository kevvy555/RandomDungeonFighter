using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Draws procedural curved wound lines on top of a body part sprite.
/// Each wound type produces a different line weight:
///   Scratch  — thin, short line
///   Cut      — medium-width, longer line
///   DeepWound — thick, long gash
/// Lines use a deterministic random seed per body-part so they don't flicker
/// between frames but still look different across parts and creatures.
/// </summary>
internal sealed class WoundLineRenderer
{
    private Texture2D? _pixel;

    // ── Line sizes (normalised to part pixel size) ────────────────────
    private const float ScratchLength   = 0.25f;
    private const float ScratchWidth    = 1.0f;   // 1 pixel minimum
    private const float CutLength       = 0.45f;
    private const float CutWidth        = 2.0f;
    private const float DeepWoundLength = 0.65f;
    private const float DeepWoundWidth  = 3.0f;

    // Wound line colours — dark red/brown tones, no tint on the part itself
    private static readonly Color ScratchColor   = new(120, 40, 40, 180);
    private static readonly Color CutColor       = new(160, 30, 30, 210);
    private static readonly Color DeepWoundColor = new(180, 20, 20, 240);

    // Maximum lines drawn per category to avoid visual clutter
    private const int MaxScratchLines   = 8;
    private const int MaxCutLines       = 5;
    private const int MaxDeepWoundLines = 3;

    // Bezier curve segments — more segments = smoother curve
    private const int CurveSegments = 6;

    /// <summary>
    /// Initialises the renderer with a 1x1 white pixel texture for line drawing.
    /// </summary>
    public void Init(Texture2D? pixel)
    {
        _pixel = pixel;
    }

    /// <summary>
    /// Draws wound lines for a single body part at the given screen rectangle.
    /// Lines are drawn as slightly-curved Bezier segments using the pixel texture.
    /// </summary>
    /// <param name="sb">Active SpriteBatch (Begin already called).</param>
    /// <param name="partCentre">Screen-space centre of the body part.</param>
    /// <param name="partWidth">Pixel width of the part.</param>
    /// <param name="partHeight">Pixel height of the part.</param>
    /// <param name="partRotation">Total rotation of the part in radians.</param>
    /// <param name="scratchCount">Number of scratch wounds.</param>
    /// <param name="cutCount">Number of cut wounds (sharp + blunt combined).</param>
    /// <param name="deepWoundCount">Number of deep wounds (sharp + blunt combined).</param>
    /// <param name="seed">Deterministic seed for random placement (e.g. body part component ID hash).</param>
    public void DrawWoundLines(
        SpriteBatch sb,
        Vector2 partCentre,
        float partWidth,
        float partHeight,
        float partRotation,
        int scratchCount,
        int cutCount,
        int deepWoundCount,
        int seed)
    {
        if (_pixel is null)
            return;

        if (scratchCount <= 0 && cutCount <= 0 && deepWoundCount <= 0)
            return;

        var rng = new DeterministicRng(seed);
        var partSize = Math.Max(partWidth, partHeight);

        // Draw in order: scratches (lightest) → cuts → deep wounds (on top)
        var scratchesToDraw = Math.Min(scratchCount, MaxScratchLines);
        for (int i = 0; i < scratchesToDraw; i++)
        {
            DrawSingleWoundLine(sb, partCentre, partWidth, partHeight, partRotation, partSize,
                ScratchLength, ScratchWidth, ScratchColor, ref rng);
        }

        var cutsToDraw = Math.Min(cutCount, MaxCutLines);
        for (int i = 0; i < cutsToDraw; i++)
        {
            DrawSingleWoundLine(sb, partCentre, partWidth, partHeight, partRotation, partSize,
                CutLength, CutWidth, CutColor, ref rng);
        }

        var deepToDraw = Math.Min(deepWoundCount, MaxDeepWoundLines);
        for (int i = 0; i < deepToDraw; i++)
        {
            DrawSingleWoundLine(sb, partCentre, partWidth, partHeight, partRotation, partSize,
                DeepWoundLength, DeepWoundWidth, DeepWoundColor, ref rng);
        }
    }

    /// <summary>
    /// Draws a single curved wound line as a quadratic Bezier approximation.
    /// The start/end are randomly placed within the part bounds, and a control
    /// point is offset perpendicular to the line to create a slight curve.
    /// </summary>
    private void DrawSingleWoundLine(
        SpriteBatch sb,
        Vector2 partCentre,
        float partWidth,
        float partHeight,
        float partRotation,
        float partSize,
        float lengthFrac,
        float lineWidth,
        Color color,
        ref DeterministicRng rng)
    {
        // Random position within the part (±40% from centre to keep lines on the part)
        var cx = rng.NextFloat(-0.4f, 0.4f) * partWidth;
        var cy = rng.NextFloat(-0.4f, 0.4f) * partHeight;

        // Random angle for the wound line direction
        var angle = rng.NextFloat(0f, MathHelper.Pi);

        var halfLen = lengthFrac * partSize * 0.5f;

        // Start and end in local part space
        var dx = MathF.Cos(angle) * halfLen;
        var dy = MathF.Sin(angle) * halfLen;
        var localStart = new Vector2(cx - dx, cy - dy);
        var localEnd   = new Vector2(cx + dx, cy + dy);

        // Control point offset perpendicular to the line for curvature
        var curveAmount = rng.NextFloat(-0.3f, 0.3f) * halfLen;
        var perpX = -MathF.Sin(angle) * curveAmount;
        var perpY =  MathF.Cos(angle) * curveAmount;
        var localControl = new Vector2(cx + perpX, cy + perpY);

        // Draw the curved line as segments of a quadratic Bezier
        var prev = RotateAndOffset(localStart, partRotation, partCentre);
        for (int seg = 1; seg <= CurveSegments; seg++)
        {
            var t = seg / (float)CurveSegments;
            var bezierPoint = QuadraticBezier(localStart, localControl, localEnd, t);
            var curr = RotateAndOffset(bezierPoint, partRotation, partCentre);

            DrawLineSegment(sb, prev, curr, lineWidth, color);
            prev = curr;
        }
    }

    /// <summary>
    /// Evaluates a point on a quadratic Bezier curve.
    /// </summary>
    private static Vector2 QuadraticBezier(Vector2 p0, Vector2 p1, Vector2 p2, float t)
    {
        var u = 1f - t;
        return u * u * p0 + 2f * u * t * p1 + t * t * p2;
    }

    /// <summary>
    /// Rotates a local-space point by the part rotation and offsets to screen space.
    /// </summary>
    private static Vector2 RotateAndOffset(Vector2 local, float rotation, Vector2 centre)
    {
        var cos = MathF.Cos(rotation);
        var sin = MathF.Sin(rotation);
        return new Vector2(
            centre.X + local.X * cos - local.Y * sin,
            centre.Y + local.X * sin + local.Y * cos);
    }

    /// <summary>
    /// Draws a single line segment between two screen-space points using the pixel texture.
    /// </summary>
    private void DrawLineSegment(SpriteBatch sb, Vector2 from, Vector2 to, float width, Color color)
    {
        var diff = to - from;
        var length = diff.Length();
        if (length < 0.5f)
            return;

        var angle = MathF.Atan2(diff.Y, diff.X);
        var origin = new Vector2(0f, 0.5f); // pivot at left-centre of the pixel

        sb.Draw(
            _pixel!,
            from,
            null,
            color,
            angle,
            origin,
            new Vector2(length, width),
            SpriteEffects.None,
            0f);
    }

    /// <summary>
    /// Minimal deterministic PRNG for stable wound-line placement across frames.
    /// Uses a simple xorshift32 algorithm seeded per body part.
    /// </summary>
    private struct DeterministicRng
    {
        private uint _state;

        public DeterministicRng(int seed)
        {
            // Ensure non-zero state
            _state = (uint)(seed == 0 ? 1 : seed);
        }

        /// <summary>Returns the next pseudo-random uint.</summary>
        private uint Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return _state;
        }

        /// <summary>Returns a float in [min, max).</summary>
        public float NextFloat(float min, float max)
        {
            var norm = (Next() & 0x7FFFFFFF) / (float)0x7FFFFFFF;
            return min + norm * (max - min);
        }
    }
}

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Strategies;

/// <summary>
/// Draws body parts as coloured debug shapes: light pink fill with dark red outlines.
/// Head = ellipse, all other external parts = rounded rectangles.
/// Organs = ellipses with distinct per-organ colours.
/// Equipment = grey rounded rectangles.
/// </summary>
internal sealed class DebugLimbDrawStrategy : ILimbDrawStrategy
{
    // ── External part colours ────────────────────────────────────────
    private static readonly Color FillColor = new(255, 200, 200);
    private static readonly Color OutlineColor = new(180, 40, 40);
    private const int OutlineWidth = 2;

    // ── Arm-chain debug colours ──────────────────────────────────────
    private static readonly Color UpperArmFill = new(255, 120, 120);
    private static readonly Color LowerArmFill = new(120, 180, 255);
    private static readonly Color HandFill = new(120, 255, 120);
    private static readonly Color FingerFill = new(255, 255, 100);
    private static readonly Color ShoulderFill = new(255, 160, 60);

    // ── Leg-chain debug colours ─────────────────────────────────────
    private static readonly Color UpperLegFill = new(200, 140, 255);
    private static readonly Color LowerLegFill = new(140, 220, 200);
    private static readonly Color FootFill = new(210, 170, 120);
    private static readonly Color ToeFill = new(255, 190, 150);

    // ── Equipment colours ────────────────────────────────────────────
    private static readonly Color EquipmentFill = new(160, 160, 160, 180);
    private static readonly Color EquipmentOutline = new(80, 80, 80);
    private const int EquipmentOutlineWidth = 1;

    // ── Organ colours ────────────────────────────────────────────────
    private static readonly Color OrganOutline = new(100, 60, 60);
    private const int OrganOutlineWidth = 1;

    private readonly Texture2D _pixel;
    private SpriteFont? _font;

    public DebugLimbDrawStrategy(Texture2D pixel)
    {
        _pixel = pixel ?? throw new ArgumentNullException(nameof(pixel));
    }

    /// <summary>Sets a font for drawing dimension labels on debug parts.</summary>
    public void SetFont(SpriteFont? font) => _font = font;

    public void DrawLimb(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation, float transparency,
        float animPitch = 0f, float animYaw = 0f, float animRoll = 0f)
    {
        int alpha = (int)(255 * Math.Clamp(transparency, 0f, 1f));
        var fill = GetPartFill(entry.Part.PartType) with { A = (byte)alpha };

        // Determine if we need to flip the sprite (for ears)
        bool shouldFlip = entry.Part.PartType == BodyPartType.Ear && entry.IsLeftSide;
        var spriteEffects = shouldFlip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        if (entry.Part.PartType == BodyPartType.Head)
        {
            DrawEllipse(sb, screenPos, pixelWidth, pixelHeight, totalRotation, fill, OutlineColor, OutlineWidth, spriteEffects);
        }
        else
        {
            DrawRoundedRect(sb, screenPos, pixelWidth, pixelHeight, totalRotation, fill, OutlineColor, OutlineWidth, spriteEffects);
        }

        // Draw part name centred on every part.
        if (_font != null)
        {
            string name = entry.Part.PartType.ToString();
            float nameScale = 0.55f;
            var nameSize = _font.MeasureString(name) * nameScale;
            var namePos = screenPos + new Vector2(-nameSize.X * 0.5f, -nameSize.Y * 0.5f);
            DrawLabel(sb, name, namePos, nameScale, Color.Cyan);
        }

        // Draw dimension labels on arm- and leg-chain parts — one per edge.
        if (_font != null && ShowsPartDimensionLabels(entry.Part.PartType))
        {
            var p = entry.Part;
            float hw = pixelWidth * 0.5f;
            float hh = pixelHeight * 0.5f;
            float scale = 0.5f;

            // W label centred on top edge (Width = horizontal screen axis)
            string wLabel = $"W={p.Width:F3}";
            var wSize = _font.MeasureString(wLabel) * scale;
            var wPos = screenPos + new Vector2(-wSize.X * 0.5f, -hh - wSize.Y - 2);
            DrawLabel(sb, wLabel, wPos, scale, Color.White);

            if (p.PartType is BodyPartType.Foot or BodyPartType.Toe)
            {
                // Footprint: drawn height follows Depth (heel-to-toe); Height is ankle rise (small).
                string dEdgeLabel = $"D={p.Depth:F3}";
                var dEdgeSize = _font.MeasureString(dEdgeLabel) * scale;
                var dEdgePos = screenPos + new Vector2(-hw - dEdgeSize.X - 4, -dEdgeSize.Y * 0.5f);
                DrawLabel(sb, dEdgeLabel, dEdgePos, scale, Color.White);

                string hCentreLabel = $"H={p.Height:F3}";
                var hCentreSize = _font.MeasureString(hCentreLabel) * scale;
                var hCentrePos = screenPos + new Vector2(-hCentreSize.X * 0.5f, -hCentreSize.Y * 0.5f);
                DrawLabel(sb, hCentreLabel, hCentrePos, scale, Color.Yellow);
            }
            else
            {
                // H label centred on left edge (Height = vertical rendered length for arm / upper+lower leg)
                string hLabel = $"H={p.Height:F3}";
                var hSize = _font.MeasureString(hLabel) * scale;
                var hPos = screenPos + new Vector2(-hw - hSize.X - 4, -hSize.Y * 0.5f);
                DrawLabel(sb, hLabel, hPos, scale, Color.White);

                // D label inside the part (Depth = cross-section for limbs)
                string dLabel = $"D={p.Depth:F3}";
                var dSize = _font.MeasureString(dLabel) * scale;
                var dPos = screenPos + new Vector2(-dSize.X * 0.5f, -dSize.Y * 0.5f);
                DrawLabel(sb, dLabel, dPos, scale, Color.Yellow);
            }
        }
    }

    private void DrawLabel(SpriteBatch sb, string text, Vector2 pos, float scale, Color color)
    {
        if (_font == null) return;
        sb.DrawString(_font, text, pos + Vector2.One, Color.Black, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.DrawString(_font, text, pos, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    private static Color GetPartFill(BodyPartType partType) => partType switch
    {
        BodyPartType.Shoulder => ShoulderFill,
        BodyPartType.UpperArm => UpperArmFill,
        BodyPartType.LowerArm => LowerArmFill,
        BodyPartType.Hand => HandFill,
        BodyPartType.Finger => FingerFill,
        BodyPartType.UpperLeg => UpperLegFill,
        BodyPartType.LowerLeg => LowerLegFill,
        BodyPartType.Foot => FootFill,
        BodyPartType.Toe => ToeFill,
        _ => FillColor,
    };

    private static bool IsArmChain(BodyPartType partType) => partType
        is BodyPartType.Shoulder or BodyPartType.UpperArm or BodyPartType.LowerArm
        or BodyPartType.Hand or BodyPartType.Finger;

    private static bool IsLegChain(BodyPartType partType) => partType
        is BodyPartType.UpperLeg or BodyPartType.LowerLeg or BodyPartType.Foot or BodyPartType.Toe;

    private static bool ShowsPartDimensionLabels(BodyPartType partType) =>
        IsArmChain(partType) || IsLegChain(partType);

    public void DrawOrgan(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation, float transparency,
        float animPitch = 0f, float animYaw = 0f, float animRoll = 0f)
    {
        int alpha = (int)(255 * Math.Clamp(transparency, 0f, 1f));
        var fill = GetOrganColor(entry.Part.PartType) with { A = (byte)alpha };

        DrawEllipse(sb, screenPos, pixelWidth, pixelHeight, totalRotation, fill, OrganOutline, OrganOutlineWidth);
    }

    public void DrawEquipment(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation, WornItemEntry item)
    {
        // Determine if we need to flip the sprite (for ears with equipment)
        bool shouldFlip = entry.Part.PartType == BodyPartType.Ear && entry.IsLeftSide;
        var spriteEffects = shouldFlip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        DrawRoundedRect(sb, screenPos, pixelWidth, pixelHeight, totalRotation, EquipmentFill, EquipmentOutline, EquipmentOutlineWidth, spriteEffects);
    }

    public void DrawHeldItem(SpriteBatch sb, LimbLayoutEntry handEntry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation,
        Texture2D? weaponTexture, float weaponScale, float bodyPixelWidth,
        Vector2? weaponGripOriginPixels = null, float weaponWidthScale = 1f, float weaponHeightScale = 1f)
    {
        // In debug mode, draw held items as a bright cyan rectangle extending forward from the hand.
        // If a real texture is provided, use it; otherwise draw a placeholder shape.
        if (weaponTexture != null)
        {
            var targetMax = bodyPixelWidth * weaponScale;
            var texMax = (float)Math.Max(weaponTexture.Width, weaponTexture.Height);
            var uniform = targetMax / Math.Max(texMax, 1f);
            int drawW = (int)Math.Max(weaponTexture.Width * uniform * weaponWidthScale, 2f);
            int drawH = (int)Math.Max(weaponTexture.Height * uniform * weaponHeightScale, 2f);

            var origin = weaponGripOriginPixels
                ?? new Vector2(weaponTexture.Width / 2f, weaponTexture.Height * 0.8f);
            var destRect = new Rectangle((int)screenPos.X, (int)screenPos.Y, drawW, drawH);

            sb.Draw(weaponTexture, destRect, null, Color.White, totalRotation, origin, SpriteEffects.None, 0f);
        }
        else
        {
            // Placeholder: span matches computed weapon scale vs torso (no arbitrary shrink factors).
            float weaponWidth = pixelWidth * weaponWidthScale;
            float weaponHeight = bodyPixelWidth * weaponScale * weaponHeightScale;
            var weaponFill = new Color(0, 200, 255, 200);
            var weaponOutline = new Color(0, 120, 180);

            DrawRoundedRect(sb, screenPos, weaponWidth, weaponHeight, totalRotation,
                weaponFill, weaponOutline, 1);
        }
    }

    // ── Shape drawing helpers ─────────────────────────────────────────

    private void DrawRoundedRect(SpriteBatch sb, Vector2 centre, float width, float height,
        float rotation, Color fill, Color outline, int outlineThickness, SpriteEffects spriteEffects = SpriteEffects.None)
    {
        // Ensure minimum visible size.
        width = Math.Max(width, 2f);
        height = Math.Max(height, 2f);

        var origin = new Vector2(0.5f, 0.5f);
        var destRect = new Rectangle(
            (int)centre.X, (int)centre.Y,
            (int)width, (int)height);

        // Fill (the 1px texture scaled to size approximates a rounded rect at small sizes).
        sb.Draw(_pixel, destRect, null, fill, rotation, origin, spriteEffects, 0f);

        // Outline: draw 4 edges as thin rectangles.
        DrawOutlineEdges(sb, centre, width, height, rotation, outline, outlineThickness, spriteEffects);
    }

    private void DrawEllipse(SpriteBatch sb, Vector2 centre, float width, float height,
        float rotation, Color fill, Color outline, int outlineThickness, SpriteEffects spriteEffects = SpriteEffects.None)
    {
        // Force a perfect circle using the larger dimension as diameter.
        float diameter = Math.Max(Math.Max(width, height), 2f);
        float radius = diameter / 2f;

        const int segments = 24;
        float angleStep = MathHelper.TwoPi / segments;

        // Fill: draw triangle fan from centre using lines between adjacent perimeter points.
        for (int i = 0; i < segments; i++)
        {
            float a0 = i * angleStep;
            float a1 = (i + 1) * angleStep;
            var p0 = centre + new Vector2(MathF.Cos(a0) * radius, MathF.Sin(a0) * radius);
            var p1 = centre + new Vector2(MathF.Cos(a1) * radius, MathF.Sin(a1) * radius);
            // Draw a filled triangle as two lines: centre->p0->p1, approximated by centre->midpoint with thick line.
            DrawLine(sb, centre, p0, fill, (int)Math.Max(Vector2.Distance(centre, p0), 1f));
            DrawLine(sb, p0, p1, fill, (int)Math.Max(radius, 1f));
        }

        // Outline: connected line segments around the circumference.
        for (int i = 0; i < segments; i++)
        {
            float a0 = i * angleStep;
            float a1 = (i + 1) * angleStep;
            var p0 = centre + new Vector2(MathF.Cos(a0) * radius, MathF.Sin(a0) * radius);
            var p1 = centre + new Vector2(MathF.Cos(a1) * radius, MathF.Sin(a1) * radius);
            DrawLine(sb, p0, p1, outline, outlineThickness);
        }
    }

    private void DrawOutlineEdges(SpriteBatch sb, Vector2 centre, float width, float height,
        float rotation, Color colour, int thickness, SpriteEffects spriteEffects = SpriteEffects.None)
    {
        float hw = width / 2f;
        float hh = height / 2f;
        float cos = MathF.Cos(rotation);
        float sin = MathF.Sin(rotation);

        // Top edge
        DrawLine(sb,
            centre + Rotate(-hw, -hh, cos, sin),
            centre + Rotate(hw, -hh, cos, sin),
            colour, thickness);
        // Bottom edge
        DrawLine(sb,
            centre + Rotate(-hw, hh, cos, sin),
            centre + Rotate(hw, hh, cos, sin),
            colour, thickness);
        // Left edge
        DrawLine(sb,
            centre + Rotate(-hw, -hh, cos, sin),
            centre + Rotate(-hw, hh, cos, sin),
            colour, thickness);
        // Right edge
        DrawLine(sb,
            centre + Rotate(hw, -hh, cos, sin),
            centre + Rotate(hw, hh, cos, sin),
            colour, thickness);
    }

    private void DrawLine(SpriteBatch sb, Vector2 start, Vector2 end, Color colour, int thickness)
    {
        var diff = end - start;
        float length = diff.Length();
        if (length < 0.5f) return;

        float angle = MathF.Atan2(diff.Y, diff.X);
        sb.Draw(_pixel,
            new Rectangle((int)start.X, (int)start.Y, (int)length, thickness),
            null, colour, angle, Vector2.Zero, SpriteEffects.None, 0f);
    }

    private static Vector2 Rotate(float x, float y, float cos, float sin)
    {
        return new Vector2(x * cos - y * sin, x * sin + y * cos);
    }

    private static Color GetOrganColor(BodyPartType organType)
    {
        return organType switch
        {
            BodyPartType.Brain => new Color(220, 180, 220),
            BodyPartType.Heart => new Color(220, 100, 100),
            BodyPartType.Lung => new Color(180, 200, 220),
            BodyPartType.Liver => new Color(160, 120, 80),
            BodyPartType.Kidney => new Color(180, 140, 100),
            BodyPartType.Stomach => new Color(200, 200, 160),
            BodyPartType.Eye => new Color(240, 240, 220),
            _ => new Color(200, 180, 180),
        };
    }
}

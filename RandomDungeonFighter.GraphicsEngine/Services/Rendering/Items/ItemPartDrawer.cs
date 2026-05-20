using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Items;

/// <summary>
/// Draws a single item part (sprite or category fallback) into a batcher.
/// </summary>
public sealed class ItemPartDrawer
{
    private Texture2D? _pixelTexture;

    public void DrawPart(
        Batcher batcher,
        ItemPartSpriteResolver spriteResolver,
        PartDef partDef,
        ItemPartComponent part,
        Vector2 center,
        float widthPx,
        float heightPx,
        float rotationDeg)
    {
        EnsurePixelTexture();
        var spriteTexture = spriteResolver.ResolveTexture(partDef, part);

        if (spriteTexture is not null)
        {
            var rotation = MathHelper.ToRadians(rotationDeg);
            var origin = new Vector2(spriteTexture.Width / 2f, spriteTexture.Height / 2f);
            var scale = new Vector2(widthPx / spriteTexture.Width, heightPx / spriteTexture.Height);
            batcher.Draw(spriteTexture, center, null, Color.White, rotation, origin, scale, SpriteEffects.None, 0);
            return;
        }

        var fallbackColor = GetCategoryFallbackColor(partDef.Category);
        DrawRotatedRect(batcher, center, widthPx, heightPx, rotationDeg, fallbackColor);

        var patternColor = Color.White * 0.3f;
        switch (partDef.Category)
        {
            case PartCategory.Structural:
                DrawRotatedRect(batcher, center, widthPx * 0.7f, 3, rotationDeg, patternColor);
                DrawRotatedRect(batcher, center, 3, heightPx * 0.7f, rotationDeg, patternColor);
                break;
            case PartCategory.Finishing:
                DrawRotatedRect(batcher, center, widthPx - 6, heightPx - 6, rotationDeg, patternColor);
                break;
            case PartCategory.Augment:
                DrawRotatedRect(batcher, center, widthPx * 0.5f, heightPx * 0.5f, rotationDeg + 45, patternColor);
                break;
        }
    }

    private static Color GetCategoryFallbackColor(PartCategory category) =>
        category switch
        {
            PartCategory.Structural => new Color(100, 120, 180),
            PartCategory.Finishing => new Color(180, 100, 100),
            PartCategory.Augment => new Color(100, 180, 120),
            _ => Color.Gray
        };

    private void DrawRotatedRect(Batcher batcher, Vector2 center, float w, float h, float rotationDeg, Color col)
    {
        if (MathF.Abs(rotationDeg) < 0.1f)
        {
            batcher.Draw(_pixelTexture!,
                new Rectangle((int)(center.X - w / 2), (int)(center.Y - h / 2), (int)w, (int)h), col);
            return;
        }

        batcher.Draw(_pixelTexture!,
            new Rectangle((int)(center.X - w / 2), (int)(center.Y - h / 2), (int)w, (int)h), col * 0.8f);

        var rotation = MathHelper.ToRadians(rotationDeg);
        var halfW = w / 2;
        var halfH = h / 2;
        var cos = MathF.Cos(rotation);
        var sin = MathF.Sin(rotation);

        var c0 = RotatePoint(new Vector2(-halfW, -halfH), cos, sin, center);
        var c1 = RotatePoint(new Vector2(halfW, -halfH), cos, sin, center);
        var c2 = RotatePoint(new Vector2(halfW, halfH), cos, sin, center);
        var c3 = RotatePoint(new Vector2(-halfW, halfH), cos, sin, center);

        DrawLine(batcher, c0, c1, col, 2);
        DrawLine(batcher, c1, c2, col, 2);
        DrawLine(batcher, c2, c3, col, 2);
        DrawLine(batcher, c3, c0, col, 2);
    }

    private static Vector2 RotatePoint(Vector2 point, float cos, float sin, Vector2 center)
    {
        var rx = point.X * cos - point.Y * sin;
        var ry = point.X * sin + point.Y * cos;
        return new Vector2(center.X + rx, center.Y + ry);
    }

    private void DrawLine(Batcher batcher, Vector2 start, Vector2 end, Color col, float thickness = 1)
    {
        var distance = Vector2.Distance(start, end);
        var angle = MathF.Atan2(end.Y - start.Y, end.X - start.X);
        batcher.Draw(_pixelTexture!, start, null, col, angle, Vector2.Zero,
            new Vector2(distance, thickness), SpriteEffects.None, 0);
    }

    private void EnsurePixelTexture()
    {
        if (_pixelTexture is not null)
            return;
        _pixelTexture = new Texture2D(Core.GraphicsDevice, 1, 1);
        _pixelTexture.SetData(new[] { Color.White });
    }

    public void Dispose()
    {
        _pixelTexture?.Dispose();
        _pixelTexture = null;
    }
}

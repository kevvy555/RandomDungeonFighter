using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.UI;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>Nez UI drawable: armour texture (or bright green fallback), linear black damage tint, optional recent-hit tint, border.</summary>
internal sealed class CompactArmourRegionDrawable : Nez.UI.IDrawable
{
    private static readonly Dictionary<string, Texture2D?> TextureCache = new(StringComparer.Ordinal);

    public float LeftWidth { get; set; }
    public float RightWidth { get; set; }
    public float TopHeight { get; set; }
    public float BottomHeight { get; set; }
    public float MinWidth { get; set; }
    public float MinHeight { get; set; }

    private readonly Func<string, Texture2D?> _loadTexture;
    private int _borderPixels = 1;
    private string? _spriteAssetPath;
    private float _damageTintFraction;
    private bool _recentlyHit;

    public CompactArmourRegionDrawable(Func<string, Texture2D?> loadTexture)
    {
        _loadTexture = loadTexture ?? throw new ArgumentNullException(nameof(loadTexture));
    }

    public void SetPadding(float top, float bottom, float left, float right)
    {
        TopHeight = top;
        BottomHeight = bottom;
        LeftWidth = left;
        RightWidth = right;
    }

    public void SetVisualState(string? spriteAssetPath, float damageTintFraction, bool recentlyHit, int borderPixels)
    {
        _spriteAssetPath = spriteAssetPath;
        _damageTintFraction = Math.Clamp(damageTintFraction, 0f, 1f);
        _recentlyHit = recentlyHit;
        _borderPixels = Math.Clamp(borderPixels, 1, 6);
    }

    public void Draw(Batcher batcher, float x, float y, float width, float height, Color color)
    {
        var b = _borderPixels;
        var innerX = x + b;
        var innerY = y + b;
        var innerW = Math.Max(1f, width - 2f * b);
        var innerH = Math.Max(1f, height - 2f * b);
        var parentAlpha = color.A / 255f;

        Texture2D? tex = null;
        var assetName = ContentTextureAssetName.NormalizeForCompiledTexture(_spriteAssetPath);
        if (!string.IsNullOrEmpty(assetName))
        {
            lock (TextureCache)
            {
                if (!TextureCache.TryGetValue(assetName, out tex))
                {
                    tex = _loadTexture(assetName);
                    TextureCache[assetName] = tex;
                }
            }
        }

        if (tex is null)
        {
            var ga = (byte)Math.Clamp((int)(255 * parentAlpha), 0, 255);
            var g = new Color((byte)0, (byte)255, (byte)0, ga);
            batcher.DrawRect(innerX, innerY, innerW, innerH, g);
        }
        else
        {
            var tw = tex.Width;
            var th = tex.Height;
            var scale = Math.Min(innerW / tw, innerH / th);
            var dw = tw * scale;
            var dh = th * scale;
            var ox = innerX + (innerW - dw) * 0.5f;
            var oy = innerY + (innerH - dh) * 0.5f;
            var dest = new Rectangle((int)Math.Floor(ox), (int)Math.Floor(oy), Math.Max(1, (int)Math.Ceiling(dw)), Math.Max(1, (int)Math.Ceiling(dh)));
            var tint = new Color(color.R, color.G, color.B, color.A);
            batcher.Draw(tex, dest, null, Color.White * tint);

            if (_damageTintFraction > 0.0001f)
            {
                var overlayA = (byte)Math.Clamp((int)(255 * _damageTintFraction * parentAlpha), 0, 255);
                batcher.DrawRect(innerX, innerY, innerW, innerH, new Color((byte)0, (byte)0, (byte)0, overlayA));
            }
        }

        if (_recentlyHit)
        {
            var hitA = (byte)Math.Clamp((int)(120 * parentAlpha), 0, 255);
            batcher.DrawRect(innerX, innerY, innerW, innerH, new Color((byte)240, (byte)210, (byte)80, hitA));
        }

        var edgeAi = Math.Clamp((int)(220 * parentAlpha), 0, 255);
        batcher.DrawHollowRect(x, y, width, height, new Color((byte)0, (byte)0, (byte)0, (byte)edgeAi));
    }
}

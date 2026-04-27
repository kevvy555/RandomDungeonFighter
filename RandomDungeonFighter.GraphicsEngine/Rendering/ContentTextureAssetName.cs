#nullable enable
using System;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Converts stored sprite paths (e.g. from part library JSON) into asset names for
/// MonoGame <c>Content.Load&lt;Texture2D&gt;</c> (compiled XNB textures).
/// </summary>
internal static class ContentTextureAssetName
{
    private static readonly string[] TextureExtensions =
    {
        ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tga", ".xnb"
    };

    /// <summary>
    /// Returns an asset name suitable for <c>Content.Load&lt;Texture2D&gt;</c>, or null if the input is empty.
    /// </summary>
    public static string? NormalizeForCompiledTexture(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var s = raw.Trim().Replace('\\', '/');

        const string contentPrefix = "Content/";
        if (s.StartsWith(contentPrefix, StringComparison.OrdinalIgnoreCase))
            s = s[contentPrefix.Length..];

        s = s.TrimStart('/');

        foreach (var ext in TextureExtensions)
        {
            if (s.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
            {
                s = s[..^ext.Length];
                break;
            }
        }

        s = s.TrimEnd('/');
        return string.IsNullOrEmpty(s) ? null : s;
    }
}

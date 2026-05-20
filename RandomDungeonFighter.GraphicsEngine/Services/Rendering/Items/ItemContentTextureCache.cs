using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using Nez;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Items;

/// <summary>
/// Process-lifetime cache of content pipeline textures by asset path.
/// </summary>
public sealed class ItemContentTextureCache
{
    private readonly Func<string, Texture2D?>? _tryLoadTexture;
    private readonly Dictionary<string, Texture2D> _cache = new();
    private readonly HashSet<string> _delegateReturnedNull = new(StringComparer.Ordinal);

    public ItemContentTextureCache(Func<string, Texture2D?>? tryLoadTexture = null)
    {
        _tryLoadTexture = tryLoadTexture;
    }

    public Texture2D? TryLoad(string? assetPath)
    {
        if (string.IsNullOrEmpty(assetPath))
            return null;

        if (_cache.TryGetValue(assetPath, out var cached))
            return cached;

        var texture = LoadUncached(assetPath);
        if (texture is not null)
            _cache[assetPath] = texture;
        return texture;
    }

    private Texture2D? LoadUncached(string assetPath)
    {
        if (_tryLoadTexture is not null && !_delegateReturnedNull.Contains(assetPath))
        {
            try
            {
                var fromDelegate = _tryLoadTexture(assetPath);
                if (fromDelegate is not null)
                    return fromDelegate;
                _delegateReturnedNull.Add(assetPath);
            }
            catch
            {
                // fall through to Core loaders
            }
        }

        try
        {
            return Core.Content.Load<Texture2D>(assetPath);
        }
        catch
        {
            // fall through
        }

        try
        {
            return Core.Scene?.Content?.LoadTexture(assetPath);
        }
        catch
        {
            return null;
        }
    }

    public void Clear()
    {
        _cache.Clear();
        _delegateReturnedNull.Clear();
    }
}

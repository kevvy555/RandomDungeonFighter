using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Items;

/// <summary>
/// Tier-2 cache of master-resolution assembled item render targets, keyed by visual state hash.
/// Also supports entity-id lookups for floor drops.
/// </summary>
public sealed class ItemVisualCacheService : IDisposable
{
    private readonly IDefinitionStore _definitionStore;
    private readonly ItemRenderer _renderer;
    private readonly Dictionary<string, RenderTarget2D> _assemblyByVisualKey = new();
    private readonly Dictionary<EntityId, CachedEntityEntry> _assemblyByEntityId = new();

    private sealed class CachedEntityEntry
    {
        public required string VisualKey { get; init; }
        public required RenderTarget2D Texture { get; init; }
    }

    public ItemVisualCacheService(IDefinitionStore definitionStore, Func<string, Texture2D?>? tryLoadTexture = null)
    {
        _definitionStore = definitionStore;
        var textureCache = new ItemContentTextureCache(tryLoadTexture);
        _renderer = new ItemRenderer(definitionStore, textureCache);
    }

    /// <summary>Shared content texture cache (e.g. for canvas direct draw).</summary>
    public ItemContentTextureCache ContentTextures => _renderer.ContentTextures;

    public ItemPartSpriteResolver CreateSpriteResolver() => _renderer.CreateSpriteResolver();

    public ItemPartDrawer CreatePartDrawer() => _renderer.CreatePartDrawer();

    /// <summary>
    /// Gets or bakes a master assembly texture for the item visual state.
    /// </summary>
    public RenderTarget2D? GetOrBakeAssembly(ItemInstance? item)
    {
        if (item is null || item.Parts.Count == 0)
            return null;

        ItemPartLibraryExtents.RehydrateFromDefinitions(item, _definitionStore);

        var visualKey = ItemVisualCacheKey.Compute(item);
        if (string.IsNullOrEmpty(visualKey))
            return null;

        if (_assemblyByVisualKey.TryGetValue(visualKey, out var cached))
            return cached;

        var baked = _renderer.BakeAssembly(item, ItemVisualConstants.MasterBakeSize, ItemVisualConstants.MasterBakeSize);
        if (baked is null)
            return null;

        _assemblyByVisualKey[visualKey] = baked;
        return baked;
    }

    /// <summary>
    /// Floor drops: cache by entity id, rebake when visual key changes.
    /// </summary>
    public RenderTarget2D? GetOrBakeForEntity(EntityId entityId, ItemInstance? item)
    {
        if (item is null || item.Parts.Count == 0)
        {
            RemoveEntity(entityId);
            return null;
        }

        var visualKey = ItemVisualCacheKey.Compute(item);
        if (_assemblyByEntityId.TryGetValue(entityId, out var existing)
            && existing.VisualKey == visualKey)
            return existing.Texture;

        RemoveEntity(entityId);
        var tex = GetOrBakeAssembly(item);
        if (tex is null)
            return null;

        _assemblyByEntityId[entityId] = new CachedEntityEntry { VisualKey = visualKey, Texture = tex };
        return tex;
    }

    public void RemoveEntity(EntityId entityId)
    {
        _assemblyByEntityId.Remove(entityId);
    }

    public void InvalidateAll()
    {
        var unique = new HashSet<RenderTarget2D>();
        foreach (var rt in _assemblyByVisualKey.Values)
            unique.Add(rt);
        foreach (var rt in unique)
            rt.Dispose();
        _assemblyByVisualKey.Clear();
        _assemblyByEntityId.Clear();
    }

    public void Dispose()
    {
        InvalidateAll();
        _renderer.Dispose();
    }
}

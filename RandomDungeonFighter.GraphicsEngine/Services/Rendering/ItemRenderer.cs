using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Items;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Bakes an <see cref="ItemInstance"/> into a <see cref="RenderTarget2D"/>.
/// Prefer <see cref="ItemVisualCacheService"/> for cached master-resolution assemblies.
/// Per-part rotation is baked here; hand/facing rotation is applied in <see cref="CreatureLimbRenderer"/>.
/// </summary>
public sealed class ItemRenderer : IDisposable
{
    private readonly IDefinitionStore _definitionStore;
    private readonly ItemContentTextureCache _textureCache;
    private readonly ItemPartSpriteResolver _spriteResolver;
    private readonly ItemPartDrawer _partDrawer;

    public ItemRenderer(IDefinitionStore definitionStore)
        : this(definitionStore, new ItemContentTextureCache())
    {
    }

    internal ItemRenderer(IDefinitionStore definitionStore, ItemContentTextureCache textureCache)
    {
        _definitionStore = definitionStore;
        _textureCache = textureCache;
        _spriteResolver = new ItemPartSpriteResolver(definitionStore, textureCache);
        _partDrawer = new ItemPartDrawer();
    }

    internal ItemContentTextureCache ContentTextures => _textureCache;

    internal ItemPartSpriteResolver CreateSpriteResolver() => _spriteResolver;

    internal ItemPartDrawer CreatePartDrawer() => _partDrawer;

    /// <summary>
    /// Bakes the item at master or custom resolution. Caller owns the RT unless obtained via cache service.
    /// </summary>
    public RenderTarget2D? BakeAssembly(ItemInstance item, int width, int height)
    {
        if (ItemRendererPolicy.ShouldSkipItemBake(item, item?.Parts.Count ?? 0))
            return null;

        ItemPartLibraryExtents.RehydrateFromDefinitions(item, _definitionStore);
        _spriteResolver.SetItemTagsForBake(item);

        if (!ItemAssemblyLayout.TryBuildItemLayout(item, width, height, 1f, _definitionStore, out var entries))
            return null;

        return BakeParts(entries, width, height);
    }

    /// <summary>
    /// Legacy API: renders at the given size. Prefer <see cref="BakeAssembly"/> or cache service.
    /// </summary>
    public RenderTarget2D? RenderItem(ItemInstance item, int width, int height) =>
        BakeAssembly(item, width, height);

    /// <summary>
    /// Bakes a single part into a render target (dropped-part sprites, previews).
    /// </summary>
    public RenderTarget2D? RenderPart(ItemPartComponent part, int width, int height)
    {
        var definitionFound = part is not null && _definitionStore.TryGetPart(part.DefinitionId, out _);
        if (ItemRendererPolicy.ShouldSkipPartBake(part, definitionFound))
            return null;

        ItemPartLibraryExtents.TryApplyCanonicalExtents(part, _definitionStore);

        if (!ItemAssemblyLayout.TryBuildSinglePartLayout(part, width, height, 0.85f, _definitionStore, out var entry))
            return null;

        return BakeParts(new[] { entry }, width, height);
    }

    private RenderTarget2D? BakeParts(IReadOnlyList<PartLayoutEntry> entries, int width, int height)
    {
        var gd = Core.GraphicsDevice;
        var rt = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color,
            DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

        var oldTargets = gd.GetRenderTargets();
        gd.SetRenderTarget(rt);
        gd.Clear(Color.Transparent);

        var batcher = Graphics.Instance.Batcher;
        batcher.End();
        batcher.Begin(BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
            RasterizerState.CullCounterClockwise, null, Matrix.Identity);

        var partsDrawn = 0;
        foreach (var entry in entries)
        {
            if (entry.Part is null)
                continue;

            if (!_definitionStore.TryGetPart(entry.Part.DefinitionId, out var partDef))
                continue;

            _partDrawer.DrawPart(
                batcher,
                _spriteResolver,
                partDef,
                entry.Part,
                new Vector2(entry.ScreenX, entry.ScreenY),
                entry.WidthPx,
                entry.HeightPx,
                entry.RotationDeg);
            partsDrawn++;
        }

        batcher.End();

        if (oldTargets is { Length: > 0 })
            gd.SetRenderTargets(oldTargets);
        else
            gd.SetRenderTarget(null);

        if (ItemRendererPolicy.ShouldDisposeEmptyBake(partsDrawn))
        {
            rt.Dispose();
            return null;
        }

        return rt;
    }

    public void Dispose()
    {
        _partDrawer.Dispose();
        _spriteResolver.ClearAssignmentCache();
        _textureCache.Clear();
    }
}

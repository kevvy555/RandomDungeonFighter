using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Items;

/// <summary>
/// Resolves part sprites via Core path rules and loads textures from content.
/// Finishing variant picks are stable per part instance id (legacy ItemRenderer assignment behavior).
/// </summary>
public sealed class ItemPartSpriteResolver
{
    private readonly IDefinitionStore _definitionStore;
    private readonly ItemContentTextureCache _textureCache;
    private readonly Dictionary<Guid, string?> _resolvedAssetPathByPartId = new();
    private IReadOnlyList<string>? _currentItemTags;

    public ItemPartSpriteResolver(IDefinitionStore definitionStore, ItemContentTextureCache textureCache)
    {
        _definitionStore = definitionStore;
        _textureCache = textureCache;
    }

    /// <summary>Stable asset path for this part instance (cached per <see cref="ItemPartComponent.PartId"/>).</summary>
    public string? ResolveSpriteAssetPath(PartDef partDef, ItemPartComponent part) =>
        ResolveAssetPath(partDef, part);

    /// <summary>Sets item-level tags used for the next bake (e.g. dungeon key graphic index).</summary>
    public void SetItemTagsForBake(ItemInstance? item) =>
        _currentItemTags = item?.Tags.Count > 0 ? item.Tags.ToList() : null;

    public Texture2D? ResolveTexture(PartDef partDef, ItemPartComponent part)
    {
        var path = ResolveAssetPath(partDef, part);
        return _textureCache.TryLoad(path);
    }

    private string? ResolveAssetPath(PartDef partDef, ItemPartComponent part)
    {
        var partId = part.PartId.Value;
        if (_resolvedAssetPathByPartId.TryGetValue(partId, out var cachedPath))
            return cachedPath;

        var path = ItemPartFlatSpritePathResolver.ResolveSpriteAssetPath(
            partDef, part, _definitionStore, _currentItemTags);
        _resolvedAssetPathByPartId[partId] = path;
        return path;
    }

    public void ClearAssignmentCache()
    {
        _resolvedAssetPathByPartId.Clear();
        _currentItemTags = null;
    }
}

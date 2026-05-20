using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Rendering.Items;
using RandomDungeonFighter.GraphicsEngine.Services.Models;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Services;

/// <summary>
/// Groups the scene's drop/placement sinks so they can be passed as a single
/// reference rather than five separate fields.
/// </summary>
internal sealed class DungeonDropRuntime
{
    /// <summary>
    /// Fallback resource-chunk sink used before a dig state is available
    /// (e.g. on the surface or before the first dungeon is entered).
    /// </summary>
    internal List<ResourceChunkEntity> FallbackDroppedResourceChunks { get; } = new();

    /// <summary>
    /// Fallback placed-object sink used before a dig state is available.
    /// </summary>
    internal List<PlacedObject> FallbackPlacedObjects { get; } = new();

    /// <summary>
    /// The active drop service wired to the monster service and combat outcome processor.
    /// Null until the monster service is available (set during construction or lazy init).
    /// </summary>
    internal WorldDropService? WorldDropService { get; set; }

    /// <summary>Parts and limbs visually present in the world as dropped items.</summary>
    internal List<DroppedPart> DroppedParts { get; } = new();

    /// <summary>Severed limbs dropped into the world before the blood drain system claimed them.</summary>
    internal List<DroppedLimb> DroppedLimbs { get; } = new();

    /// <summary>Master-resolution item assembly cache (content + baked assemblies).</summary>
    internal ItemVisualCacheService? ItemVisualCache { get; private set; }

    internal void EnsureItemVisualCache(IDefinitionStore definitionStore, Func<string, Texture2D?>? tryLoadTexture = null)
    {
        if (definitionStore is null)
            return;
        ItemVisualCache ??= new ItemVisualCacheService(definitionStore, tryLoadTexture);
    }

    internal void DisposeItemVisualCache()
    {
        ItemVisualCache?.Dispose();
        ItemVisualCache = null;
    }
}

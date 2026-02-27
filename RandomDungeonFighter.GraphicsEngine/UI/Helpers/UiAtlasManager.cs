using System.Collections.Generic;
using Nez;
using Nez.UI;
using Nez.Sprites;
using Nez.Systems;
using Nez.Textures;

namespace RandomDungeonFighter.GraphicsEngine.UI.Helpers
{
    public static class UiAtlasManager
    {
        private static readonly Dictionary<string, SpriteAtlas> AtlasCache = new();

        public static SpriteAtlas GetAtlas(string atlasPath)
        {
            if (string.IsNullOrWhiteSpace(atlasPath))
                return null;

            if (AtlasCache.TryGetValue(atlasPath, out var cachedAtlas))
                return cachedAtlas;

            var atlas = Core.Content.LoadSpriteAtlas(atlasPath);
            if (atlas != null)
                AtlasCache[atlasPath] = atlas;

            return atlas;
        }
    }
}

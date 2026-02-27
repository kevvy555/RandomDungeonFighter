using Nez;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using System;

namespace RandomDungeonFighter.GraphicsEngine.UI.Helpers
{
    public static class UIDrawableManager
    {
        public static Sprite GetSprite(string atlasPath, string spriteName)
        {
            try
            {
                var atlas = UiAtlasManager.GetAtlas(atlasPath);
                if (atlas == null)
                    return null;
                
                var sprite = atlas.GetSprite(spriteName);
                return sprite;
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to get sprite '{spriteName}' from atlas '{atlasPath}': {ex.Message}");
                return null;
            }
        }

        public static SpriteDrawable GetSpriteDrawable(string atlasPath, string spriteName)
        {
            try
            {
                var atlas = UiAtlasManager.GetAtlas(atlasPath);
                if (atlas == null)
                    return null;

                var sprite = atlas.GetSprite(spriteName);
                return sprite == null ? null : new SpriteDrawable(sprite);
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to get sprite drawable '{spriteName}' from atlas '{atlasPath}': {ex.Message}");
                return null;
            }
        }

        public static NinePatchDrawable GetNineSlice(string atlasPath, string spriteName,
            int left, int right, int top, int bottom)
        {
            var atlas = UiAtlasManager.GetAtlas(atlasPath);
            return GetNineSlice(atlas, spriteName, left, right, top, bottom);
        }

        public static NinePatchDrawable GetNineSlice(SpriteAtlas atlas, string spriteName, int left, int right, int top, int bottom)
        {
            if (atlas == null || string.IsNullOrWhiteSpace(spriteName))
                return null;

            try
            {
                var sprite = atlas.GetSprite(spriteName);
                return sprite == null ? null : new NinePatchDrawable(sprite, left, right, top, bottom);
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to get nine-slice sprite '{spriteName}': {ex.Message}");
                return null;
            }
        }
    }
}

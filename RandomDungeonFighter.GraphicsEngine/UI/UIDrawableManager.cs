using Nez.Sprites;
using Nez.Textures;
using Nez.UI;

namespace RandomDungeonFighter.GraphicsEngine.UI
{
    public static class UIDrawableManager
    {
        public static Sprite GetSprite(string atlasPath, string spriteName)
        {
            var atlas = UiAtlasManager.GetAtlas(atlasPath);
            return atlas?.GetSprite(spriteName);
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

            var sprite = atlas.GetSprite(spriteName);
            return sprite == null ? null : new NinePatchDrawable(sprite, left, right, top, bottom);
        }
    }
}

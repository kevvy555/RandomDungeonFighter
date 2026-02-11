using Microsoft.Xna.Framework.Content;

namespace RandomDungeonFighter.Desktop;

public static class ContentCache
{
    public static ContentManager? Content { get; set; }

    public static T? TryGet<T>(string assetName) where T : class
    {
        if (Content is null)
            return null;

        try
        {
            return Content.Load<T>(assetName);
        }
        catch
        {
            return null;
        }
    }
}

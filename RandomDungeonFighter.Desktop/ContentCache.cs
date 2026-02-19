using System;
using Microsoft.Xna.Framework.Content;
using RandomDungeonFighter.CoreGameEngine.Debugging;

namespace RandomDungeonFighter.Desktop;

public static class ContentCache
{
    public static ContentManager? Content { get; set; }

    public static string LastError { get; private set; } = string.Empty;
    public static int ErrorCount { get; private set; }

    public static void ClearErrors()
    {
        LastError = string.Empty;
        ErrorCount = 0;
    }

    public static T? TryGet<T>(string assetName) where T : class
    {
        if (Content is null)
            return null;

        try
        {
            return Content.Load<T>(assetName);
        }
        catch (Exception ex)
        {
            ErrorCount++;
            var msg = $"Failed to load '{assetName}' as {typeof(T).Name}: {ex.GetType().Name}: {ex.Message}";
            LastError = string.IsNullOrWhiteSpace(LastError) ? msg : (LastError + "\n" + msg);
            DebugLog.Log(msg, DebugLogSeverity.Error, ex);
            return null;
        }
    }
}

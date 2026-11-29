using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Transient display/audio edits. All other persisted settings are retained unchanged.</summary>
public sealed record SettingsDraft(bool Fullscreen, int Width, int Height, bool VSync,
    float Master, float Music, float Effects, bool Muted)
{
    public static SettingsDraft From(GameSettings settings, int fallbackWidth, int fallbackHeight) =>
        new(settings.DungeonFullscreen, settings.DisplayWidth ?? fallbackWidth,
            settings.DisplayHeight ?? fallbackHeight, settings.VSync,
            settings.MasterVolume, settings.MusicVolume, settings.EffectsVolume, settings.AudioMuted);

    public GameSettings Apply(GameSettings original)
    {
        if (Width <= 0 || Height <= 0 || !ValidVolume(Master) || !ValidVolume(Music) || !ValidVolume(Effects))
            throw new ArgumentOutOfRangeException(nameof(SettingsDraft), "Invalid display or audio settings.");
        return new GameSettings
        {
            DungeonTileSize = original.DungeonTileSize,
            DungeonFullscreen = Fullscreen,
            DisplayWidth = Width, DisplayHeight = Height, VSync = VSync,
            PlayerSpeedPerSecond = original.PlayerSpeedPerSecond,
            DungeonScrollMargin = original.DungeonScrollMargin,
            DungeonZoomMultiplier = original.DungeonZoomMultiplier,
            MasterVolume = Master, MusicVolume = Music, EffectsVolume = Effects, AudioMuted = Muted,
            GameTimeSettings = original.GameTimeSettings,
            CorpseSettings = original.CorpseSettings,
            ScrapCleanupGameSeconds = original.ScrapCleanupGameSeconds
        };
    }

    private static bool ValidVolume(float value) => float.IsFinite(value) && value >= 0 && value <= 1;
}

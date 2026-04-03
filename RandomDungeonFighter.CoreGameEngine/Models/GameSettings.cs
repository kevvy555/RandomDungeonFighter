namespace RandomDungeonFighter.CoreGameEngine.Models;

public sealed class GameSettings
{
    public int DungeonTileSize { get; set; } = 40;
    public bool DungeonFullscreen { get; set; } = true;
    public double PlayerSpeedPerSecond { get; set; } = 0.35;
    public int DungeonScrollMargin { get; set; } = 480;
    public double DungeonZoomMultiplier { get; set; } = 1.35;

    // ── Audio ───────────────────────────────────────────────────────
    /// <summary>Master volume (0.0–1.0). Scales all other volumes.</summary>
    public float MasterVolume { get; set; } = 0.8f;

    /// <summary>Music volume (0.0–1.0). Currently unused but reserved.</summary>
    public float MusicVolume { get; set; } = 0.7f;

    /// <summary>Sound effects volume (0.0–1.0).</summary>
    public float EffectsVolume { get; set; } = 0.8f;

    /// <summary>If true, all audio output is muted regardless of volume levels.</summary>
    public bool AudioMuted { get; set; }
}

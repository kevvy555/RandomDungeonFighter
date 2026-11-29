namespace RandomDungeonFighter.CoreGameEngine.Models;

public sealed class GameSettings
{
    public int DungeonTileSize { get; set; } = 40;
    public bool DungeonFullscreen { get; set; } = true;
    // Optional desktop display preferences; absent in older settings files.
    public int? DisplayWidth { get; set; }
    public int? DisplayHeight { get; set; }
    public bool VSync { get; set; } = true;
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

    // ── Time ────────────────────────────────────────────────────────
    /// <summary>In-game time progression settings.</summary>
    public GameTimeSettings GameTimeSettings { get; set; } = new();

    // ── Corpse Decay ────────────────────────────────────────────────
    /// <summary>Corpse rot and decay behaviour settings.</summary>
    public CorpseSettings CorpseSettings { get; set; } = new();

    // ── Scrap ───────────────────────────────────────────────────────
    /// <summary>
    /// Game-seconds a scrap object lives before automatic cleanup.
    /// Default is 86 400 (one game-day at multiplier 1x).
    /// </summary>
    public double ScrapCleanupGameSeconds { get; set; } = 86400.0;
}

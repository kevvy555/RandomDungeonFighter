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

    // ── Display (windowed) ───────────────────────────────────────────
    /// <summary>Last windowed client width. Persisted; invalid values are replaced on load.</summary>
    public int WindowWidth { get; set; } = 1920;

    /// <summary>Last windowed client height. Persisted; invalid values are replaced on load.</summary>
    public int WindowHeight { get; set; } = 1080;

    /// <summary>
    /// Ensures <see cref="WindowWidth"/> / <see cref="WindowHeight"/> are usable after JSON load (missing keys deserialize as 0).
    /// </summary>
    public void NormalizeWindowSize(int minWidth = 640, int minHeight = 360)
    {
        if (WindowWidth < minWidth || WindowHeight < minHeight)
        {
            WindowWidth = 1920;
            WindowHeight = 1080;
        }
    }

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

using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.Services.Time;

/// <summary>
/// Tracks elapsed in-game time with a configurable speed multiplier.
/// Call <see cref="Update"/> once per frame with the real-time delta.
/// </summary>
public sealed class GameTimeService
{
    private const double SecondsPerGameDay = 86_400.0;
    private const double GameDaysPerGameMonth = 30.0;

    private readonly GameTimeSettings _settings;

    public GameTimeService(GameTimeSettings settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    /// <summary>Total accumulated game-seconds since world creation.</summary>
    public double TotalGameSeconds { get; set; }

    /// <summary>Game-time delta produced by the most recent <see cref="Update"/> call.</summary>
    public double DeltaGameTime { get; private set; }

    /// <summary>When true, <see cref="Update"/> does not advance time.</summary>
    public bool IsPaused { get; set; }

    /// <summary>
    /// Advances the game clock by <paramref name="realDeltaSeconds"/> scaled by the multiplier.
    /// No-ops when <see cref="IsPaused"/> is true.
    /// </summary>
    public void Update(double realDeltaSeconds)
    {
        if (IsPaused || realDeltaSeconds <= 0.0)
        {
            DeltaGameTime = 0.0;
            return;
        }

        DeltaGameTime = realDeltaSeconds * _settings.GameTimeMultiplier;
        TotalGameSeconds += DeltaGameTime;
    }

    /// <summary>Converts a game-seconds value to game-days.</summary>
    public double ToGameDays(double gameSeconds) => gameSeconds / SecondsPerGameDay;

    /// <summary>Converts a game-seconds value to game-months (1 game-month = 30 game-days).</summary>
    public double ToGameMonths(double gameSeconds) => gameSeconds / (SecondsPerGameDay * GameDaysPerGameMonth);

    /// <summary>
    /// Returns true if at least <paramref name="durationGameDays"/> game-days have elapsed
    /// since <paramref name="startGameSeconds"/>.
    /// </summary>
    public bool HasElapsed(double startGameSeconds, double durationGameDays)
    {
        double requiredSeconds = durationGameDays * SecondsPerGameDay;
        return (TotalGameSeconds - startGameSeconds) >= requiredSeconds;
    }
}

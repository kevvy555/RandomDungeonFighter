namespace RandomDungeonFighter.CoreGameEngine.Sound;

/// <summary>
/// Abstraction for playing game sound effects.
/// Implemented in the graphics layer; referenced by core-engine code that needs to trigger audio.
/// </summary>
public interface ISoundService
{
    /// <summary>Plays a random variant of the given sound at full (non-positional) volume.</summary>
    void Play(GameSoundId id);

    /// <summary>
    /// Plays a random variant of the given sound with volume and stereo pan derived
    /// from the distance and direction between <paramref name="sourceX"/>,<paramref name="sourceY"/>
    /// and the current listener (player) position.
    /// </summary>
    void PlayAt(GameSoundId id, float sourceX, float sourceY);

    /// <summary>
    /// Updates the listener (player) position so that positional audio can calculate
    /// volume falloff and stereo pan.  Call once per frame.
    /// </summary>
    void SetListenerPosition(float x, float y);

    /// <summary>Sets the master volume (0–1). Persisted via GameSettings.</summary>
    void SetMasterVolume(float volume);

    /// <summary>Sets the effects volume (0–1). Persisted via GameSettings.</summary>
    void SetEffectsVolume(float volume);

    /// <summary>Mutes or unmutes all audio.</summary>
    void SetMuted(bool muted);

    /// <summary>Current effective master volume (0–1).</summary>
    float MasterVolume { get; }

    /// <summary>Current effective effects volume (0–1).</summary>
    float EffectsVolume { get; }

    /// <summary>Whether audio is currently muted.</summary>
    bool IsMuted { get; }
}

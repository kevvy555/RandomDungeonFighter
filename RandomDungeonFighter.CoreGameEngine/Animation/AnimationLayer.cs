namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// Represents a single animation layer with blending and playback control.
/// Layers can be combined to create complex animation states (e.g., walk + swing).
/// </summary>
public sealed class AnimationLayer
{
    /// <summary>
    /// Unique identifier for this layer (e.g., "walk", "swing", "idle").
    /// </summary>
    public required string LayerId { get; init; }

    /// <summary>
    /// Priority of this layer. Higher priority layers override lower priority layers for affected parts.
    /// Default: 0 (lowest priority).
    /// </summary>
    public required int Priority { get; init; }

    /// <summary>
    /// The animation clip this layer plays.
    /// </summary>
    public required AnimationClip Clip { get; init; }

    /// <summary>
    /// Blend weight for this layer (0.0 to 1.0).
    /// 0.0 = layer has no effect, 1.0 = layer has full effect.
    /// </summary>
    public float Weight { get; set; } = 1.0f;

    /// <summary>
    /// Current playback time in seconds.
    /// </summary>
    public float CurrentTime { get; set; } = 0f;

    /// <summary>
    /// Playback speed multiplier. 1.0 = normal speed, 2.0 = double speed, 0.5 = half speed.
    /// </summary>
    public float PlaybackSpeed { get; set; } = 1.0f;

    /// <summary>
    /// Blend mode for this layer (Replace or Additive).
    /// </summary>
    public AnimationBlendMode BlendMode { get; init; } = AnimationBlendMode.Replace;

    /// <summary>
    /// Mask defining which body parts this layer affects.
    /// If null, the layer affects all parts in its clip.
    /// </summary>
    public BodyPartMask? AffectedParts { get; init; }

    /// <summary>
    /// Whether this layer has finished playing (only relevant for non-looping clips).
    /// </summary>
    public bool IsFinished => !Clip.IsLooping && CurrentTime >= Clip.DurationSeconds;

    /// <summary>
    /// Advances the animation by the given time delta.
    /// </summary>
    /// <param name="deltaTime">Time elapsed since the last tick, in seconds.</param>
    public void Tick(float deltaTime)
    {
        if (Weight <= 0f)
            return; // Skip inactive layers

        CurrentTime += deltaTime * PlaybackSpeed;

        // Handle looping
        if (Clip.IsLooping && CurrentTime >= Clip.DurationSeconds)
        {
            CurrentTime %= Clip.DurationSeconds;
        }
        else if (CurrentTime > Clip.DurationSeconds)
        {
            CurrentTime = Clip.DurationSeconds; // Clamp to end for non-looping clips
        }
    }

    /// <summary>
    /// Returns all animation events that were triggered between the previous time and current time.
    /// </summary>
    /// <param name="previousTime">The time before the last tick.</param>
    /// <param name="newTime">The time after the last tick.</param>
    /// <returns>A collection of events that occurred in the time interval.</returns>
    public IReadOnlyCollection<AnimationEvent> GetTriggeredEvents(float previousTime, float newTime)
    {
        if (Weight <= 0f)
            return Array.Empty<AnimationEvent>(); // Inactive layers don't fire events

        return Clip.GetEventsInRange(previousTime, newTime);
    }

    /// <summary>
    /// Resets the layer to the start of its clip.
    /// </summary>
    public void Reset()
    {
        CurrentTime = 0f;
    }

    /// <summary>
    /// Samples the current pose from this layer.
    /// </summary>
    /// <returns>The pose at the current playback time.</returns>
    public AnimationPose SamplePose()
    {
        return Clip.SamplePose(CurrentTime);
    }
}

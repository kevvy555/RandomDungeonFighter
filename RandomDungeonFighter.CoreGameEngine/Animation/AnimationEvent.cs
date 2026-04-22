namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// Represents a tagged event that occurs at a specific time in an animation sequence.
/// Used to synchronize gameplay logic with animation timing (e.g., damage on "impact", sound on "footstep").
/// </summary>
public sealed record AnimationEvent
{
    /// <summary>
    /// Unique identifier for this event type (e.g., "impact", "footstep", "windup_start", "release_projectile").
    /// </summary>
    public required string EventId { get; init; }

    /// <summary>
    /// Time position of this event in seconds from the start of the animation clip.
    /// Must be >= 0 and <= the clip's total duration.
    /// </summary>
    public required float TimeSeconds { get; init; }

    /// <summary>
    /// Optional metadata associated with this event (e.g., hit strength, particle effect name).
    /// Null if no metadata is needed.
    /// </summary>
    public Dictionary<string, object>? Metadata { get; init; }

    /// <summary>
    /// Validates that the event has sensible values.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown if EventId is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if TimeSeconds is negative.</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(EventId))
            throw new ArgumentException("EventId cannot be null or whitespace.", nameof(EventId));

        if (TimeSeconds < 0f)
            throw new ArgumentOutOfRangeException(nameof(TimeSeconds), TimeSeconds, "Event time cannot be negative.");
    }
}

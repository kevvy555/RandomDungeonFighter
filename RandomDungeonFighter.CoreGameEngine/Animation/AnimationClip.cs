namespace RandomDungeonFighter.CoreGameEngine.Animation;

using RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// A reusable animation clip composed of multiple tracks and events.
/// Represents a complete animation sequence (e.g., walk, idle, swing) that can be sampled at any time.
/// </summary>
public sealed class AnimationClip
{
    private readonly Dictionary<(BodyPartType, int), AnimationTrack> _tracks = new();
    private readonly List<AnimationEvent> _events = new();

    /// <summary>
    /// Unique identifier for this animation clip (e.g., "humanoid_walk", "sword_swing_heavy").
    /// </summary>
    public required string ClipId { get; init; }

    /// <summary>
    /// Total duration of this animation in seconds.
    /// </summary>
    public required float DurationSeconds { get; init; }

    /// <summary>
    /// Whether this animation should loop when it reaches the end.
    /// </summary>
    public required bool IsLooping { get; init; }

    /// <summary>
    /// Read-only access to all tracks in this clip.
    /// </summary>
    public IReadOnlyCollection<AnimationTrack> Tracks => _tracks.Values;

    /// <summary>
    /// Read-only access to all events in this clip.
    /// </summary>
    public IReadOnlyList<AnimationEvent> Events => _events;

    /// <summary>
    /// Adds an animation track to this clip.
    /// </summary>
    /// <param name="track">The track to add.</param>
    /// <exception cref="ArgumentException">Thrown if a track for this part/side already exists.</exception>
    public void AddTrack(AnimationTrack track)
    {
        var key = (track.PartType, track.SideIndex);

        if (_tracks.ContainsKey(key))
            throw new ArgumentException($"Track for {track.PartType} (side {track.SideIndex}) already exists in clip '{ClipId}'.", nameof(track));

        _tracks[key] = track;
    }

    /// <summary>
    /// Adds an animation event to this clip.
    /// </summary>
    /// <param name="evt">The event to add.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if the event time exceeds the clip duration.</exception>
    public void AddEvent(AnimationEvent evt)
    {
        evt.Validate();

        if (evt.TimeSeconds > DurationSeconds)
            throw new ArgumentOutOfRangeException(nameof(evt), evt.TimeSeconds, $"Event time {evt.TimeSeconds:F3}s exceeds clip duration {DurationSeconds:F3}s.");

        _events.Add(evt);
    }

    /// <summary>
    /// Samples all tracks at a specific time and returns an AnimationPose.
    /// </summary>
    /// <param name="timeSeconds">The time to sample, in seconds from the start of the clip.</param>
    /// <returns>A pose containing the interpolated state of all animated parts.</returns>
    public AnimationPose SamplePose(float timeSeconds)
    {
        // Handle looping
        float sampleTime = timeSeconds;
        if (IsLooping && DurationSeconds > 0f)
        {
            sampleTime = timeSeconds % DurationSeconds;
            if (sampleTime < 0f)
                sampleTime += DurationSeconds;
        }
        else
        {
            // Clamp to clip duration for non-looping clips
            sampleTime = Math.Clamp(timeSeconds, 0f, DurationSeconds);
        }

        var pose = new AnimationPose();

        foreach (var track in _tracks.Values)
        {
            var keyframe = track.Evaluate(sampleTime);
            pose.SetPartPose(
                keyframe.PartType,
                keyframe.SideIndex,
                keyframe.PlaneRotationRadians,
                keyframe.OffsetX,
                keyframe.OffsetY,
                keyframe.ForeshorteningPitchRadians,
                keyframe.FacingTiltRadians,
                keyframe.SideTiltRadians
            );
        }

        return pose;
    }

    /// <summary>
    /// Returns all events that occur within the specified time range (inclusive start, exclusive end).
    /// Useful for detecting events that fired between the previous frame and current frame.
    /// </summary>
    /// <param name="startTime">Start of the time range (inclusive).</param>
    /// <param name="endTime">End of the time range (exclusive).</param>
    /// <returns>A collection of events that fall within the range.</returns>
    public IReadOnlyCollection<AnimationEvent> GetEventsInRange(float startTime, float endTime)
    {
        // Handle looping wrap-around
        if (IsLooping && endTime < startTime)
        {
            // Time wrapped around (e.g., from 0.9s to 0.1s in a 1.0s clip)
            var beforeWrap = _events.Where(e => e.TimeSeconds >= startTime && e.TimeSeconds <= DurationSeconds).ToList();
            var afterWrap = _events.Where(e => e.TimeSeconds >= 0f && e.TimeSeconds < endTime).ToList();
            return beforeWrap.Concat(afterWrap).ToList();
        }

        return _events
            .Where(e => e.TimeSeconds >= startTime && e.TimeSeconds < endTime)
            .ToList();
    }

    /// <summary>
    /// Validates the clip for correctness (all tracks have keyframes, duration is positive, etc.).
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if the clip is invalid.</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ClipId))
            throw new InvalidOperationException("ClipId cannot be null or whitespace.");

        if (DurationSeconds <= 0f)
            throw new InvalidOperationException($"Clip '{ClipId}' must have a positive duration (got {DurationSeconds:F3}s).");

        foreach (var track in _tracks.Values)
        {
            if (track.KeyframeCount == 0)
                throw new InvalidOperationException($"Track for {track.PartType} (side {track.SideIndex}) in clip '{ClipId}' has no keyframes.");
        }
    }
}

namespace RandomDungeonFighter.CoreGameEngine.Animation;

using RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// A sorted collection of keyframes for a single body part, with linear interpolation support.
/// Represents the animation curve for one part across an entire animation clip.
/// </summary>
public sealed class AnimationTrack
{
    private readonly List<AnimationKeyframe> _keyframes = new();
    private bool _isSorted = true;

    /// <summary>
    /// The body part this track animates.
    /// </summary>
    public required BodyPartType PartType { get; init; }

    /// <summary>
    /// The side index for bilateral parts (0 = left, 1 = right).
    /// </summary>
    public required int SideIndex { get; init; }

    /// <summary>
    /// The number of keyframes in this track.
    /// </summary>
    public int KeyframeCount => _keyframes.Count;

    /// <summary>
    /// Read-only access to the keyframes in this track.
    /// </summary>
    public IReadOnlyList<AnimationKeyframe> Keyframes => _keyframes;

    /// <summary>
    /// Adds a keyframe to this track. Invalidates sort order until next evaluation.
    /// </summary>
    /// <param name="keyframe">The keyframe to add.</param>
    /// <exception cref="ArgumentException">Thrown if the keyframe's PartType or SideIndex doesn't match the track.</exception>
    public void AddKeyframe(AnimationKeyframe keyframe)
    {
        if (keyframe.PartType != PartType)
            throw new ArgumentException($"Keyframe part type {keyframe.PartType} does not match track part type {PartType}.", nameof(keyframe));

        if (keyframe.SideIndex != SideIndex)
            throw new ArgumentException($"Keyframe side index {keyframe.SideIndex} does not match track side index {SideIndex}.", nameof(keyframe));

        keyframe.Validate();
        _keyframes.Add(keyframe);
        _isSorted = false;
    }

    /// <summary>
    /// Evaluates the track at a specific time using linear interpolation between keyframes.
    /// </summary>
    /// <param name="timeSeconds">The time to sample, in seconds from the start of the animation.</param>
    /// <returns>An interpolated keyframe representing the part's state at the given time.</returns>
    public AnimationKeyframe Evaluate(float timeSeconds)
    {
        EnsureSorted();

        if (_keyframes.Count == 0)
        {
            // No keyframes: return default (no rotation, no offset)
            return new AnimationKeyframe
            {
                PartType = PartType,
                SideIndex = SideIndex,
                TimeSeconds = timeSeconds,
                PlaneRotationRadians = 0f,
                OffsetX = 0f,
                OffsetY = 0f,
                ForeshorteningPitchRadians = 0f,
                FacingTiltRadians = 0f,
                SideTiltRadians = 0f
            };
        }

        if (_keyframes.Count == 1 || timeSeconds <= _keyframes[0].TimeSeconds)
        {
            // Only one keyframe, or time is before first keyframe: return first keyframe value
            var first = _keyframes[0];
            return first with { TimeSeconds = timeSeconds };
        }

        if (timeSeconds >= _keyframes[^1].TimeSeconds)
        {
            // Time is after last keyframe: return last keyframe value
            var last = _keyframes[^1];
            return last with { TimeSeconds = timeSeconds };
        }

        // Find the two keyframes to interpolate between
        for (int i = 0; i < _keyframes.Count - 1; i++)
        {
            var k0 = _keyframes[i];
            var k1 = _keyframes[i + 1];

            if (timeSeconds >= k0.TimeSeconds && timeSeconds <= k1.TimeSeconds)
            {
                // Linear interpolation
                float t = (timeSeconds - k0.TimeSeconds) / (k1.TimeSeconds - k0.TimeSeconds);

                return new AnimationKeyframe
                {
                    PartType = PartType,
                    SideIndex = SideIndex,
                    TimeSeconds = timeSeconds,
                    PlaneRotationRadians = Lerp(k0.PlaneRotationRadians, k1.PlaneRotationRadians, t),
                    OffsetX = Lerp(k0.OffsetX, k1.OffsetX, t),
                    OffsetY = Lerp(k0.OffsetY, k1.OffsetY, t),
                    ForeshorteningPitchRadians = Lerp(k0.ForeshorteningPitchRadians, k1.ForeshorteningPitchRadians, t),
                    FacingTiltRadians = Lerp(k0.FacingTiltRadians, k1.FacingTiltRadians, t),
                    SideTiltRadians = Lerp(k0.SideTiltRadians, k1.SideTiltRadians, t)
                };
            }
        }

        // Should never reach here if keyframes are sorted correctly
        return _keyframes[^1] with { TimeSeconds = timeSeconds };
    }

    private void EnsureSorted()
    {
        if (!_isSorted)
        {
            _keyframes.Sort((a, b) => a.TimeSeconds.CompareTo(b.TimeSeconds));
            _isSorted = true;
        }
    }

    private static float Lerp(float a, float b, float t)
    {
        return a + (b - a) * t;
    }
}

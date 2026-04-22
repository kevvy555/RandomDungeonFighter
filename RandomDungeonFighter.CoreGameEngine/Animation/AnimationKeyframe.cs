namespace RandomDungeonFighter.CoreGameEngine.Animation;

using RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// Represents a single keyframe for one body part at a specific time in an animation sequence.
/// Immutable value type for efficient storage and sharing across animation clips.
/// </summary>
public sealed record AnimationKeyframe
{
    /// <summary>
    /// The body part this keyframe affects (e.g., UpperArm, LowerLeg).
    /// </summary>
    public required BodyPartType PartType { get; init; }

    /// <summary>
    /// The side index for bilateral parts (0 = left, 1 = right).
    /// For singular parts (e.g., torso, head), this should be 0.
    /// </summary>
    public required int SideIndex { get; init; }

    /// <summary>
    /// Time position of this keyframe in seconds from the start of the animation clip.
    /// Must be >= 0 and <= the clip's total duration.
    /// </summary>
    public required float TimeSeconds { get; init; }

    /// <summary>
    /// Rotation angle in radians for this body part at this keyframe.
    /// Positive values rotate counter-clockwise (standard math convention).
    /// </summary>
    public required float PlaneRotationRadians { get; init; }

    /// <summary>
    /// Horizontal offset from the rest layout position (normalized units).
    /// Positive values move right, negative values move left.
    /// Default: 0 (no offset).
    /// </summary>
    public float OffsetX { get; init; } = 0f;

    /// <summary>
    /// Vertical offset from the rest layout position (normalized units).
    /// Positive values move down, negative values move up (top-down coordinate system).
    /// Default: 0 (no offset).
    /// </summary>
    public float OffsetY { get; init; } = 0f;

    /// <summary>
    /// Pitch angle in radians (forward/backward tilt toward or away from the camera).
    /// 0 = fully flat on screen (full visible length).
    /// PI/2 = pointing directly at/away from camera (zero visible length).
    /// The renderer uses cos(pitch) to scale the visible height of the segment.
    /// Default: 0 (no foreshortening).
    /// </summary>
    public float ForeshorteningPitchRadians { get; init; } = 0f;

    /// <summary>
    /// Yaw angle in radians (left/right turn). Used by head foreshortening and joint limits.
    /// Default: 0.
    /// </summary>
    public float FacingTiltRadians { get; init; } = 0f;

    /// <summary>
    /// Roll angle in radians (side tilt). Default: 0.
    /// </summary>
    public float SideTiltRadians { get; init; } = 0f;

    /// <summary>
    /// Validates that the keyframe has sensible values.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if TimeSeconds is negative.</exception>
    public void Validate()
    {
        if (TimeSeconds < 0f)
            throw new ArgumentOutOfRangeException(nameof(TimeSeconds), TimeSeconds, "Keyframe time cannot be negative.");
    }
}

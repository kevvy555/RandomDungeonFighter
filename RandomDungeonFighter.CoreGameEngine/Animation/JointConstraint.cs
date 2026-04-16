namespace RandomDungeonFighter.CoreGameEngine.Animation;

using RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// Defines articulation limits for a body part joint.
/// Used to constrain animation rotation values to realistic ranges (e.g., elbow can't bend backwards).
/// </summary>
public sealed record JointConstraint
{
    /// <summary>
    /// The type of joint this constraint applies to.
    /// </summary>
    public required JointType JointType { get; init; }

    /// <summary>
    /// Minimum rotation angle in radians.
    /// </summary>
    public float MinRotationRadians { get; init; } = float.MinValue;

    /// <summary>
    /// Maximum rotation angle in radians.
    /// </summary>
    public float MaxRotationRadians { get; init; } = float.MaxValue;

    /// <summary>
    /// Rest rotation angle in radians (the natural "relaxed" position).
    /// </summary>
    public float RestRotationRadians { get; init; } = 0f;

    /// <summary>
    /// Clamps the given rotation value to the constraint limits.
    /// </summary>
    /// <param name="rotation">The rotation value to clamp.</param>
    /// <returns>The clamped rotation value.</returns>
    public float Clamp(float rotation)
    {
        return Math.Clamp(rotation, MinRotationRadians, MaxRotationRadians);
    }

    /// <summary>
    /// Returns the default humanoid joint constraints.
    /// These are typical ranges for human-like anatomy.
    /// </summary>
    public static IReadOnlyDictionary<BodyPartType, JointConstraint> HumanoidDefaults { get; } = new Dictionary<BodyPartType, JointConstraint>
    {
        // Head: Can rotate approximately ±90° (looking left/right)
        [BodyPartType.Head] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI / 2f,  // -90°
            MaxRotationRadians = MathF.PI / 2f,   // +90°
            RestRotationRadians = 0f
        },

        // Upper arm (shoulder): Ball socket, wide range of motion
        [BodyPartType.UpperArm] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI,       // -180°
            MaxRotationRadians = MathF.PI,        // +180°
            RestRotationRadians = 0f
        },

        // Lower arm (elbow): Hinge joint, can't hyperextend much
        [BodyPartType.LowerArm] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = -0.1f,           // Slight hyperextension (~-6°)
            MaxRotationRadians = 2.6f,            // Flex to ~150°
            RestRotationRadians = 0f
        },

        // Hand (wrist): Ball socket but limited range
        [BodyPartType.Hand] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI / 3f,  // -60°
            MaxRotationRadians = MathF.PI / 3f,   // +60°
            RestRotationRadians = 0f
        },

        // Fingers: Hinge joints, can curl but not hyperextend
        [BodyPartType.Finger] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = 0f,
            MaxRotationRadians = 1.57f,           // ~90°
            RestRotationRadians = 0f
        },

        // Upper leg (hip): Ball socket, moderate range
        [BodyPartType.UpperLeg] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -1.57f,          // -90° (back)
            MaxRotationRadians = 2.0f,            // ~115° (forward)
            RestRotationRadians = 0f
        },

        // Lower leg (knee): Hinge joint, bends backward
        [BodyPartType.LowerLeg] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = -2.4f,           // ~-135° (bent)
            MaxRotationRadians = 0.1f,            // Slight hyperextension
            RestRotationRadians = 0f
        },

        // Foot (ankle): Ball socket but limited range
        [BodyPartType.Foot] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -0.7f,           // -40° (flex)
            MaxRotationRadians = 0.7f,            // +40° (extend)
            RestRotationRadians = 0f
        },

        // Toes: Hinge joints
        [BodyPartType.Toe] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = -0.5f,           // -30°
            MaxRotationRadians = 0.5f,            // +30°
            RestRotationRadians = 0f
        },

        // Tail: Multiple ball sockets, very flexible
        [BodyPartType.Tail] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI,
            MaxRotationRadians = MathF.PI,
            RestRotationRadians = 0f
        }
    };
}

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
    /// Minimum yaw angle in radians (left/right turn).
    /// </summary>
    public float MinYawRadians { get; init; } = float.MinValue;

    /// <summary>
    /// Maximum yaw angle in radians (left/right turn).
    /// </summary>
    public float MaxYawRadians { get; init; } = float.MaxValue;

    /// <summary>
    /// Minimum pitch angle in radians (forward/backward tilt).
    /// </summary>
    public float MinPitchRadians { get; init; } = float.MinValue;

    /// <summary>
    /// Maximum pitch angle in radians (forward/backward tilt).
    /// </summary>
    public float MaxPitchRadians { get; init; } = float.MaxValue;

    /// <summary>
    /// Minimum roll angle in radians (side-to-side tilt).
    /// </summary>
    public float MinRollRadians { get; init; } = float.MinValue;

    /// <summary>
    /// Maximum roll angle in radians (side-to-side tilt).
    /// </summary>
    public float MaxRollRadians { get; init; } = float.MaxValue;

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
    /// Clamps the given yaw value to the constraint limits.
    /// </summary>
    public float ClampYaw(float yaw)
    {
        return Math.Clamp(yaw, MinYawRadians, MaxYawRadians);
    }

    /// <summary>
    /// Clamps the given pitch value to the constraint limits.
    /// </summary>
    public float ClampPitch(float pitch)
    {
        return Math.Clamp(pitch, MinPitchRadians, MaxPitchRadians);
    }

    /// <summary>
    /// Clamps the given roll value to the constraint limits.
    /// </summary>
    public float ClampRoll(float roll)
    {
        return Math.Clamp(roll, MinRollRadians, MaxRollRadians);
    }

    /// <summary>
    /// Returns the default humanoid joint constraints.
    /// These are typical ranges for human-like anatomy.
    /// </summary>
    public static IReadOnlyDictionary<BodyPartType, JointConstraint> HumanoidDefaults { get; } = new Dictionary<BodyPartType, JointConstraint>
    {
        // Torso: Can twist and lean moderately
        [BodyPartType.Torso] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI,
            MaxRotationRadians = MathF.PI,
            RestRotationRadians = 0f,
            MinYawRadians = -MathF.PI / 4f,       // -45° (twist left)
            MaxYawRadians = MathF.PI / 4f,        // +45° (twist right)
            MinPitchRadians = -MathF.PI / 3f,     // -60° (bend backward)
            MaxPitchRadians = MathF.PI / 3f,      // +60° (bend forward)
            MinRollRadians = -MathF.PI / 6f,      // -30° (lean left)
            MaxRollRadians = MathF.PI / 6f        // +30° (lean right)
        },

        // Head: Can rotate approximately ±90° (looking left/right)
        [BodyPartType.Head] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI / 2f,  // -90°
            MaxRotationRadians = MathF.PI / 2f,   // +90°
            RestRotationRadians = 0f,
            MinYawRadians = -MathF.PI / 2f,       // -90° (look left)
            MaxYawRadians = MathF.PI / 2f,        // +90° (look right)
            //MinPitchRadians = -MathF.PI / 4f,     // -45° (nod up)
            //MaxPitchRadians = MathF.PI / 4f,      // +45° (nod down)
            MinPitchRadians = -MathF.PI / 2f,     // -90° (nod up)
            MaxPitchRadians = MathF.PI / 2f,      // +90° (nod down)
            MinRollRadians = -MathF.PI / 2f,      // -90° (tilt left)
            MaxRollRadians = MathF.PI / 2f        // +90° (tilt right)
            //MinRollRadians = -MathF.PI / 6f,      // -30° (tilt left)
            //MaxRollRadians = MathF.PI / 6f        // +30° (tilt right)
        },

        // Upper arm (shoulder): Ball socket, wide range of motion
        [BodyPartType.UpperArm] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI,       // -180°
            MaxRotationRadians = MathF.PI,        // +180°
            RestRotationRadians = 0f
        },

        // Lower arm (elbow): Hinge joint — flexion/extension along a single axis.
        // Slight hyperextension is allowed (MinRotation slightly negative).
        // Full flexion to approximately 150° (MaxRotation ≈ 5π/6).
        [BodyPartType.LowerArm] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = -0.1f,
            MaxRotationRadians = MathF.PI * 5f / 6f,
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

        // Fingers: locked to the hand — no independent rotation allowed.
        [BodyPartType.Finger] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = 0f,
            MaxRotationRadians = 0f,
            RestRotationRadians = 0f
        },

        // Upper leg (hip): Ball socket, moderate range
        [BodyPartType.UpperLeg] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -1.57f,          // -90° (back)
            MaxRotationRadians = 2.0f,            // ~115° (forward)
            RestRotationRadians = 0f,
            MinPitchRadians = -MathF.PI,          // Full range behind (kick backward)
            MaxPitchRadians = MathF.PI,           // Full range forward (kick forward)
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

    /// <summary>
    /// Joint constraints for a humanoid creature lying face-down (prone).
    /// Allows the torso to reach full horizontal pitch (PI/2) and legs to fold freely upward.
    /// Use in place of <see cref="HumanoidDefaults"/> when the creature's
    /// <see cref="BodyOrientation"/> is <see cref="BodyOrientation.Prone"/>.
    /// </summary>
    public static IReadOnlyDictionary<BodyPartType, JointConstraint> HumanoidProneDefaults { get; } = new Dictionary<BodyPartType, JointConstraint>
    {
        // Torso: lying flat face-down — pitch can reach PI/2, moderate lateral movement.
        [BodyPartType.Torso] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI,
            MaxRotationRadians = MathF.PI,
            RestRotationRadians = 0f,
            MinYawRadians  = -MathF.PI / 4f,       // -45° lateral twist
            MaxYawRadians  =  MathF.PI / 4f,        // +45° lateral twist
            MinPitchRadians = 0f,                   //  0° (already flat, cannot tilt up)
            MaxPitchRadians = MathF.PI / 2f,        // +90° (fully flat face-down)
            MinRollRadians = -MathF.PI / 4f,        // -45° lean
            MaxRollRadians =  MathF.PI / 4f         // +45° lean
        },

        // Head: resting face-down, can turn to either side.
        [BodyPartType.Head] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI / 2f,
            MaxRotationRadians =  MathF.PI / 2f,
            RestRotationRadians = 0f,
            MinYawRadians  = -MathF.PI / 2f,        // -90° turn to left
            MaxYawRadians  =  MathF.PI / 2f,        // +90° turn to right
            MinPitchRadians = -MathF.PI / 4f,       // -45° tilt (face slightly lifted)
            MaxPitchRadians =  MathF.PI / 4f,       // +45° tilt (face further into floor)
            MinRollRadians = -MathF.PI / 2f,
            MaxRollRadians =  MathF.PI / 2f
        },

        // Upper arm: full range — can spread wide on the ground.
        [BodyPartType.UpperArm] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI,
            MaxRotationRadians =  MathF.PI,
            RestRotationRadians = 0f,
            MinPitchRadians = 0f,
            MaxPitchRadians = MathF.PI / 2f,
            MinRollRadians  = -MathF.PI / 2f,
            MaxRollRadians  =  MathF.PI / 2f
        },

        // Lower arm: hinge — no independent swing (driven by arm-chain projection).
        [BodyPartType.LowerArm] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = 0f,
            MaxRotationRadians = 0f,
            RestRotationRadians = 0f
        },

        // Hand: moderate range in all axes.
        [BodyPartType.Hand] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI / 3f,
            MaxRotationRadians =  MathF.PI / 3f,
            RestRotationRadians = 0f
        },

        // Fingers: locked to the hand.
        [BodyPartType.Finger] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = 0f,
            MaxRotationRadians = 0f,
            RestRotationRadians = 0f
        },

        // Upper leg: can spread apart on floor; pitch range limited to lying flat.
        [BodyPartType.UpperLeg] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI / 2f,
            MaxRotationRadians =  MathF.PI / 2f,
            RestRotationRadians = 0f,
            MinPitchRadians = 0f,                   //  0° (already flat)
            MaxPitchRadians = MathF.PI / 2f,        // +90° (fully flat)
            MinYawRadians   = -MathF.PI / 3f,
            MaxYawRadians   =  MathF.PI / 3f
        },

        // Lower leg: when prone, foot freely folds upward (toward ceiling).
        // Positive rotation brings the foot up; negative locks into the ground.
        [BodyPartType.LowerLeg] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = 0f,                //  0° (leg extended)
            MaxRotationRadians = 2.4f,              // ~135° (foot raised toward ceiling)
            RestRotationRadians = 0f
        },

        // Foot: full ankle range when flat on ground.
        [BodyPartType.Foot] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI / 2f,
            MaxRotationRadians =  MathF.PI / 2f,
            RestRotationRadians = 0f
        },

        // Toes: moderate hinge.
        [BodyPartType.Toe] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = -0.5f,
            MaxRotationRadians =  0.5f,
            RestRotationRadians = 0f
        },

        // Tail: full range.
        [BodyPartType.Tail] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI,
            MaxRotationRadians =  MathF.PI,
            RestRotationRadians = 0f
        }
    };

    /// <summary>
    /// Joint constraints for a humanoid creature lying face-up (supine).
    /// Allows the torso to reach full horizontal pitch (-PI/2) and legs to lift toward the sky.
    /// Use in place of <see cref="HumanoidDefaults"/> when the creature's
    /// <see cref="BodyOrientation"/> is <see cref="BodyOrientation.Supine"/>.
    /// </summary>
    public static IReadOnlyDictionary<BodyPartType, JointConstraint> HumanoidSupineDefaults { get; } = new Dictionary<BodyPartType, JointConstraint>
    {
        // Torso: lying flat face-up — pitch can reach -PI/2, moderate lateral movement.
        [BodyPartType.Torso] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI,
            MaxRotationRadians =  MathF.PI,
            RestRotationRadians = 0f,
            MinYawRadians  = -MathF.PI / 4f,
            MaxYawRadians  =  MathF.PI / 4f,
            MinPitchRadians = -MathF.PI / 2f,       // -90° (fully flat face-up)
            MaxPitchRadians =  0f,                   //  0° (cannot tilt forward from supine)
            MinRollRadians = -MathF.PI / 4f,
            MaxRollRadians =  MathF.PI / 4f
        },

        // Head: resting face-up, can turn to either side or lift chin slightly.
        [BodyPartType.Head] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI / 2f,
            MaxRotationRadians =  MathF.PI / 2f,
            RestRotationRadians = 0f,
            MinYawRadians  = -MathF.PI / 2f,
            MaxYawRadians  =  MathF.PI / 2f,
            MinPitchRadians = -MathF.PI / 4f,       // -45° (head tilted, chin toward chest)
            MaxPitchRadians =  MathF.PI / 6f,       // +30° (chin slightly up)
            MinRollRadians = -MathF.PI / 2f,
            MaxRollRadians =  MathF.PI / 2f
        },

        // Upper arm: full range — can spread wide along the ground.
        [BodyPartType.UpperArm] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI,
            MaxRotationRadians =  MathF.PI,
            RestRotationRadians = 0f,
            MinPitchRadians = -MathF.PI / 2f,
            MaxPitchRadians =  0f,
            MinRollRadians  = -MathF.PI / 2f,
            MaxRollRadians  =  MathF.PI / 2f
        },

        // Lower arm: hinge — no independent swing.
        [BodyPartType.LowerArm] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = 0f,
            MaxRotationRadians = 0f,
            RestRotationRadians = 0f
        },

        // Hand: moderate range in all axes.
        [BodyPartType.Hand] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI / 3f,
            MaxRotationRadians =  MathF.PI / 3f,
            RestRotationRadians = 0f
        },

        // Fingers: locked to the hand.
        [BodyPartType.Finger] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = 0f,
            MaxRotationRadians = 0f,
            RestRotationRadians = 0f
        },

        // Upper leg: can spread apart and lift toward the sky.
        [BodyPartType.UpperLeg] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI / 2f,
            MaxRotationRadians =  MathF.PI / 2f,
            RestRotationRadians = 0f,
            MinPitchRadians = -MathF.PI / 2f,       // -90° (legs raised toward ceiling)
            MaxPitchRadians =  0f,                   //  0° (flat; cannot tip forward from supine)
            MinYawRadians   = -MathF.PI / 3f,
            MaxYawRadians   =  MathF.PI / 3f
        },

        // Lower leg: same as standing — bends toward the body (now the ceiling side).
        [BodyPartType.LowerLeg] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = -2.4f,             // ~-135° (fully bent toward body)
            MaxRotationRadians =  0.1f,             // slight hyperextension
            RestRotationRadians = 0f
        },

        // Foot: full ankle range.
        [BodyPartType.Foot] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI / 2f,
            MaxRotationRadians =  MathF.PI / 2f,
            RestRotationRadians = 0f
        },

        // Toes: moderate hinge.
        [BodyPartType.Toe] = new JointConstraint
        {
            JointType = JointType.Hinge,
            MinRotationRadians = -0.5f,
            MaxRotationRadians =  0.5f,
            RestRotationRadians = 0f
        },

        // Tail: full range.
        [BodyPartType.Tail] = new JointConstraint
        {
            JointType = JointType.BallSocket,
            MinRotationRadians = -MathF.PI,
            MaxRotationRadians =  MathF.PI,
            RestRotationRadians = 0f
        }
    };
}

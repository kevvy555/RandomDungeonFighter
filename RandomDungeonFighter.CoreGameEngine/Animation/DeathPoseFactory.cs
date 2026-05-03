using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// Produces a static <see cref="AnimationPose"/> that represents a creature's
/// flat, sprawled-out death position.
///
/// Prone  (face-down): pitch is positive (into the floor).
/// Supine (face-up):   pitch is negative (toward the sky).
///
/// All limb rotations are expressed in the local frame of each joint, clamped
/// to the corresponding orientation-specific joint constraints
/// (<see cref="JointConstraint.HumanoidProneDefaults"/> /
/// <see cref="JointConstraint.HumanoidSupineDefaults"/>).
/// </summary>
public static class DeathPoseFactory
{
    /// <summary>
    /// Creates a death pose for the given body orientation.
    /// Returns an empty (rest) pose when orientation is <see cref="BodyOrientation.Standing"/>.
    /// </summary>
    public static AnimationPose Create(BodyOrientation orientation)
    {
        return orientation switch
        {
            BodyOrientation.Prone  => CreateProne(),
            BodyOrientation.Supine => CreateSupine(),
            _                      => new AnimationPose()
        };
    }

    // ── Prone (face-down) ────────────────────────────────────────────

    private static AnimationPose CreateProne()
    {
        var pose = new AnimationPose();

        // Torso: fully flat, face-down (max pitch for prone constraints = PI/2).
        pose.SetPartPose(BodyPartType.Torso, 0,
            rotation: 0f, offsetX: 0f, offsetY: 0f,
            pitch: MathF.PI / 2f);

        // Head: turned to one side so it rests on a cheek rather than the nose.
        pose.SetPartPose(BodyPartType.Head, 0,
            rotation: 0f, offsetX: 0f, offsetY: 0f,
            pitch: MathF.PI / 4f, yaw: MathF.PI / 4f);

        // Arms: swept outward — left arm to the left, right arm to the right.
        // sideIndex 0 = left, 1 = right.
        pose.SetPartPose(BodyPartType.UpperArm, 0,
            rotation: -MathF.PI / 2f, offsetX: 0f, offsetY: 0f,
            pitch: MathF.PI / 2f);  // left arm out

        pose.SetPartPose(BodyPartType.UpperArm, 1,
            rotation:  MathF.PI / 2f, offsetX: 0f, offsetY: 0f,
            pitch: MathF.PI / 2f);  // right arm out

        pose.SetPartPose(BodyPartType.LowerArm, 0, rotation: 0f);
        pose.SetPartPose(BodyPartType.LowerArm, 1, rotation: 0f);
        pose.SetPartPose(BodyPartType.Hand, 0, rotation: 0f);
        pose.SetPartPose(BodyPartType.Hand, 1, rotation: 0f);

        // Legs: slightly apart, fully extended, lying flat.
        pose.SetPartPose(BodyPartType.UpperLeg, 0,
            rotation:  MathF.PI / 12f, offsetX: 0f, offsetY: 0f,
            pitch: MathF.PI / 2f);  // left leg, 15° outward

        pose.SetPartPose(BodyPartType.UpperLeg, 1,
            rotation: -MathF.PI / 12f, offsetX: 0f, offsetY: 0f,
            pitch: MathF.PI / 2f);  // right leg, 15° outward

        pose.SetPartPose(BodyPartType.LowerLeg, 0, rotation: 0f);
        pose.SetPartPose(BodyPartType.LowerLeg, 1, rotation: 0f);
        pose.SetPartPose(BodyPartType.Foot, 0, rotation: 0f);
        pose.SetPartPose(BodyPartType.Foot, 1, rotation: 0f);

        return pose;
    }

    // ── Supine (face-up) ─────────────────────────────────────────────

    private static AnimationPose CreateSupine()
    {
        var pose = new AnimationPose();

        // Torso: fully flat, face-up (min pitch for supine constraints = -PI/2).
        pose.SetPartPose(BodyPartType.Torso, 0,
            rotation: 0f, offsetX: 0f, offsetY: 0f,
            pitch: -MathF.PI / 2f);

        // Head: resting naturally face-up, chin slightly toward chest.
        pose.SetPartPose(BodyPartType.Head, 0,
            rotation: 0f, offsetX: 0f, offsetY: 0f,
            pitch: -MathF.PI / 4f);

        // Arms: swept outward at sides, lying flat on the ground.
        pose.SetPartPose(BodyPartType.UpperArm, 0,
            rotation: -MathF.PI / 2f, offsetX: 0f, offsetY: 0f,
            pitch: -MathF.PI / 2f);  // left arm out

        pose.SetPartPose(BodyPartType.UpperArm, 1,
            rotation:  MathF.PI / 2f, offsetX: 0f, offsetY: 0f,
            pitch: -MathF.PI / 2f);  // right arm out

        pose.SetPartPose(BodyPartType.LowerArm, 0, rotation: 0f);
        pose.SetPartPose(BodyPartType.LowerArm, 1, rotation: 0f);
        pose.SetPartPose(BodyPartType.Hand, 0, rotation: 0f);
        pose.SetPartPose(BodyPartType.Hand, 1, rotation: 0f);

        // Legs: slightly apart, fully extended, lying flat.
        pose.SetPartPose(BodyPartType.UpperLeg, 0,
            rotation:  MathF.PI / 12f, offsetX: 0f, offsetY: 0f,
            pitch: -MathF.PI / 2f);  // left leg, 15° outward

        pose.SetPartPose(BodyPartType.UpperLeg, 1,
            rotation: -MathF.PI / 12f, offsetX: 0f, offsetY: 0f,
            pitch: -MathF.PI / 2f);  // right leg, 15° outward

        pose.SetPartPose(BodyPartType.LowerLeg, 0, rotation: 0f);
        pose.SetPartPose(BodyPartType.LowerLeg, 1, rotation: 0f);
        pose.SetPartPose(BodyPartType.Foot, 0, rotation: 0f);
        pose.SetPartPose(BodyPartType.Foot, 1, rotation: 0f);

        return pose;
    }
}

using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Animation;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Pure conversion of the existing top-down pose conventions into upright rig axes.</summary>
public readonly record struct JointPoseMapping(Vector3 Rotation, Vector3 Translation)
{
    public static JointPoseMapping Resolve(PartPose pose, JointConstraint? constraint, float torsoWidth)
    {
        float rotation = Finite(pose.RotationRadians);
        float pitch = Finite(pose.PitchRadians);
        float yaw = Finite(pose.YawRadians);
        float roll = Finite(pose.RollRadians);
        if (constraint is not null)
        {
            rotation = constraint.Clamp(rotation);
            pitch = constraint.ClampPitch(pitch);
            yaw = constraint.ClampYaw(yaw);
            roll = constraint.ClampRoll(roll);
        }
        // Legacy plane is horizontal (top-down), with forward in negative screen Y.
        // Apply plane twist about local up, depth pitch about local right,
        // side tilt about local forward. Offset units are normalized torso widths.
        return new JointPoseMapping(new Vector3(-pitch, rotation + yaw, roll),
            new Vector3(Finite(pose.OffsetX) * torsoWidth, 0, -Finite(pose.OffsetY) * torsoWidth));
    }

    private static float Finite(float value) => float.IsFinite(value) ? value : 0;
}

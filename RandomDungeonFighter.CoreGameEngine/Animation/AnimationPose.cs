namespace RandomDungeonFighter.CoreGameEngine.Animation;

using RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// A snapshot of per-part transforms at a specific moment in time.
/// Represents the result of evaluating one or more animation clips.
/// </summary>
public sealed class AnimationPose
{
    private readonly Dictionary<(BodyPartType, int), PartPose> _partPoses = new();

    /// <summary>
    /// Sets the pose for a specific body part.
    /// </summary>
    /// <param name="partType">The type of body part.</param>
    /// <param name="sideIndex">The side index (0 = left, 1 = right).</param>
    /// <param name="rotation">Rotation in radians.</param>
    /// <param name="offsetX">Horizontal offset from rest position (normalized units).</param>
    /// <param name="offsetY">Vertical offset from rest position (normalized units).</param>
    /// <param name="pitch">Pitch in radians (forward/backward tilt for foreshortening).</param>
    /// <param name="yaw">Yaw in radians (left/right turn for foreshortening).</param>
    /// <param name="roll">Roll in radians (side-to-side tilt for foreshortening).</param>
    public void SetPartPose(BodyPartType partType, int sideIndex, float rotation, float offsetX = 0f, float offsetY = 0f, float pitch = 0f, float yaw = 0f, float roll = 0f)
    {
        var key = (partType, sideIndex);
        _partPoses[key] = new PartPose(rotation, offsetX, offsetY, pitch, yaw, roll);
    }

    /// <summary>
    /// Tries to get the pose for a specific body part.
    /// </summary>
    /// <param name="partType">The type of body part.</param>
    /// <param name="sideIndex">The side index (0 = left, 1 = right).</param>
    /// <param name="pose">The pose output if found.</param>
    /// <returns>True if the part has a pose defined, false otherwise.</returns>
    public bool TryGetPartPose(BodyPartType partType, int sideIndex, out PartPose pose)
    {
        var key = (partType, sideIndex);
        return _partPoses.TryGetValue(key, out pose);
    }

    /// <summary>
    /// Returns all part poses in this animation pose.
    /// </summary>
    public IReadOnlyDictionary<(BodyPartType PartType, int SideIndex), PartPose> AllPoses => _partPoses;

    /// <summary>
    /// Blends this pose with another pose using linear interpolation.
    /// </summary>
    /// <param name="other">The other pose to blend with.</param>
    /// <param name="weight">Blend weight (0.0 = this pose, 1.0 = other pose).</param>
    /// <returns>A new blended pose.</returns>
    public AnimationPose Blend(AnimationPose other, float weight)
    {
        weight = Math.Clamp(weight, 0f, 1f);
        var blended = new AnimationPose();

        // Start with all parts from this pose
        foreach (var kvp in _partPoses)
        {
            var key = kvp.Key;
            var thisPose = kvp.Value;

            if (other._partPoses.TryGetValue(key, out var otherPose))
            {
                // Both poses have this part: interpolate
                var blendedRotation = Lerp(thisPose.RotationRadians, otherPose.RotationRadians, weight);
                var blendedOffsetX = Lerp(thisPose.OffsetX, otherPose.OffsetX, weight);
                var blendedOffsetY = Lerp(thisPose.OffsetY, otherPose.OffsetY, weight);
                var blendedPitch = Lerp(thisPose.PitchRadians, otherPose.PitchRadians, weight);
                var blendedYaw = Lerp(thisPose.YawRadians, otherPose.YawRadians, weight);
                var blendedRoll = Lerp(thisPose.RollRadians, otherPose.RollRadians, weight);

                blended.SetPartPose(key.Item1, key.Item2, blendedRotation, blendedOffsetX, blendedOffsetY, blendedPitch, blendedYaw, blendedRoll);
            }
            else
            {
                // Only this pose has this part: blend towards zero rotation/offset
                var blendedRotation = Lerp(thisPose.RotationRadians, 0f, weight);
                var blendedOffsetX = Lerp(thisPose.OffsetX, 0f, weight);
                var blendedOffsetY = Lerp(thisPose.OffsetY, 0f, weight);
                var blendedPitch = Lerp(thisPose.PitchRadians, 0f, weight);
                var blendedYaw = Lerp(thisPose.YawRadians, 0f, weight);
                var blendedRoll = Lerp(thisPose.RollRadians, 0f, weight);

                blended.SetPartPose(key.Item1, key.Item2, blendedRotation, blendedOffsetX, blendedOffsetY, blendedPitch, blendedYaw, blendedRoll);
            }
        }

        // Add parts that only exist in the other pose
        foreach (var kvp in other._partPoses)
        {
            var key = kvp.Key;
            if (!_partPoses.ContainsKey(key))
            {
                var otherPose = kvp.Value;

                // Blend from zero to other pose
                var blendedRotation = Lerp(0f, otherPose.RotationRadians, weight);
                var blendedOffsetX = Lerp(0f, otherPose.OffsetX, weight);
                var blendedOffsetY = Lerp(0f, otherPose.OffsetY, weight);
                var blendedPitch = Lerp(0f, otherPose.PitchRadians, weight);
                var blendedYaw = Lerp(0f, otherPose.YawRadians, weight);
                var blendedRoll = Lerp(0f, otherPose.RollRadians, weight);

                blended.SetPartPose(key.Item1, key.Item2, blendedRotation, blendedOffsetX, blendedOffsetY, blendedPitch, blendedYaw, blendedRoll);
            }
        }

        return blended;
    }

    private static float Lerp(float a, float b, float t)
    {
        return a + (b - a) * t;
    }
}

/// <summary>
/// Represents the transform state of a single body part in a pose.
/// </summary>
/// <param name="RotationRadians">Rotation angle in radians.</param>
/// <param name="OffsetX">Horizontal offset from rest position (normalized units).</param>
/// <param name="OffsetY">Vertical offset from rest position (normalized units).</param>
public readonly record struct PartPose(float RotationRadians, float OffsetX, float OffsetY, float PitchRadians = 0f, float YawRadians = 0f, float RollRadians = 0f);

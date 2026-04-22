using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

/// <summary>
/// Applies torso yaw (twist), pitch (bend forward/back), and roll (lean sideways)
/// to shift child anchor points (shoulders, hips, head) so that arm and leg
/// foreshortening strategies project from the correct shifted positions.
///
/// This strategy MUST run before <see cref="ArmForeshorteningStrategy"/> and
/// <see cref="LegForeshorteningStrategy"/> so that those strategies pick up the
/// shifted anchor offsets.
///
/// Yaw (twist):
///   Near-side shoulder/hip shifts forward (-Y), far-side shifts backward (+Y).
///   Amount = sin(yaw) * half-torso-width.
///
/// Pitch (bend forward/back):
///   Torso height compresses by cos(pitch). Head and shoulder Y positions shift
///   downward (forward bend) or upward (backward bend).
///
/// Roll (lean):
///   Shoulder/hip line tilts: one side rises, the other drops.
///   Amount = sin(roll) * half-torso-height.
/// </summary>
public sealed class TorsoForeshorteningStrategy : IForeshorteningStrategy
{
    /// <summary>
    /// Part types whose positions are shifted by torso orientation changes.
    /// </summary>
    private static readonly BodyPartType[] AffectedChildTypes =
    [
        BodyPartType.Shoulder,
        BodyPartType.UpperArm,
        BodyPartType.Head,
        BodyPartType.UpperLeg,
        BodyPartType.Wing,
        BodyPartType.Tail
    ];

    /// <inheritdoc />
    public void PostProcess(
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup)
    {
        // Find the torso entry. There is exactly one torso (sideIndex 0).
        var torsoKey = (BodyPartType.Torso, 0);
        if (!result.TryGetValue(torsoKey, out var torsoPose))
            return;
        if (!entryLookup.TryGetValue(torsoKey, out var torsoEntry))
            return;

        float yaw = torsoPose.AnimYaw;
        float pitch = torsoPose.AnimPitch;
        float roll = torsoPose.AnimRoll;

        // Early out if no torso orientation.
        if (MathF.Abs(yaw) < 0.001f && MathF.Abs(pitch) < 0.001f && MathF.Abs(roll) < 0.001f)
            return;

        float halfTorsoW = torsoEntry.NormSize.X * 0.5f;
        float halfTorsoH = torsoEntry.NormSize.Y * 0.5f;

        // Precompute trig values.
        float sinYaw = MathF.Sin(yaw);
        float sinPitch = MathF.Sin(pitch);
        float cosPitch = MathF.Cos(pitch);
        float sinRoll = MathF.Sin(roll);

        // ── Torso itself: pitch compresses visible height ──────────────────
        // The renderer uses AnimPitch with cos(pitch) to scale height.
        // Already stored from the base pass — no modification needed here
        // since the base pass already sets torsoPose.AnimPitch.

        // ── Shift child anchor points ─────────────────────────────────────
        foreach (var key in new List<(BodyPartType, int)>(result.Keys))
        {
            bool isAffected = false;
            foreach (var affected in AffectedChildTypes)
            {
                if (key.Item1 == affected)
                {
                    isAffected = true;
                    break;
                }
            }
            if (!isAffected)
                continue;

            if (!result.TryGetValue(key, out var childPose))
                continue;
            if (!entryLookup.TryGetValue(key, out var childEntry))
                continue;

            // Vector from torso centre to this child's rest position.
            var relativePos = childEntry.RestOffset - torsoEntry.RestOffset;

            float dx = 0f;
            float dy = 0f;

            // ── Yaw (twist) ───────────────────────────────────────────────
            // Parts to the left of torso centre (negative X) shift forward
            // when yaw > 0 (twist right), and vice versa.
            // The Y shift is proportional to the part's lateral distance and sin(yaw).
            if (MathF.Abs(yaw) > 0.001f)
            {
                // Forward/backward shift based on lateral position.
                // Parts further from centre shift more.
                dy += -relativePos.X * sinYaw;
            }

            // ── Pitch (bend forward/back) ─────────────────────────────────
            // Bending forward (positive pitch): parts above torso centre
            // shift downward and forward. The vertical compression pulls
            // the top of the torso (shoulders, head) toward the centre.
            if (MathF.Abs(pitch) > 0.001f)
            {
                // Vertical compression: parts above centre move down, below move up.
                float yCompression = relativePos.Y * (cosPitch - 1f);
                dy += yCompression;

                // Forward shift for upper parts (head, shoulders move forward when bending).
                // Parts above torso centre (negative relativePos.Y) shift forward (negative Y)
                // when pitch is positive (bending forward).
                dx += 0f; // No lateral shift from pitch.
                dy += -relativePos.Y * sinPitch * 0.3f; // Subtle forward lean.
            }

            // ── Roll (lean sideways) ──────────────────────────────────────
            // Leaning right (positive roll): left shoulder rises, right drops.
            // The Y shift is proportional to the part's lateral distance and sin(roll).
            if (MathF.Abs(roll) > 0.001f)
            {
                // Parts to the left (negative X) rise (negative Y) when rolling right.
                float yTilt = -relativePos.X * sinRoll;
                dy += yTilt;
            }

            // Apply the offset shift to the child's existing animation offset.
            var shiftedOffset = childPose.AnimOffset + new Vector2(dx, dy);
            result[key] = new JointPoseApplier.AppliedPose(
                shiftedOffset,
                childPose.AnimRotation,
                childPose.AnimPitch,
                childPose.IsBackFacing,
                childPose.AnimYaw,
                childPose.AnimRoll);
        }
    }
}

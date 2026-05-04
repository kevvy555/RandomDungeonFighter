using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation;

/// <summary>
/// The result of <see cref="JointPoseApplier.Apply"/>: per-part applied poses
/// plus the whole-body offset computed by the leg foreshortening strategy.
/// </summary>
/// <param name="Poses">
/// Per-part pose results keyed by (PartType, SideIndex).
/// </param>
/// <param name="BodyOffset">
/// Normalised body-space offset (torso width = 1.0) to add to the creature's
/// screen anchor point. <see cref="Vector2.Zero"/> when no whole-body shift is active.
/// </param>
public readonly record struct PoseApplicationResult(
    Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> Poses,
    Vector2 BodyOffset);

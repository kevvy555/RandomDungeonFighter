using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation;

/// <summary>
/// Converts an <see cref="AnimationPose"/> into per-entry animation offsets and rotations
/// using hierarchical pivot accumulation. Parent transforms cascade into children:
/// when an upper arm rotates, the lower arm, hand, and fingers follow automatically.
///
/// Algorithm:
///   1. Sort entries by hierarchy depth (roots first).
///   2. For each entry, look up the pose rotation/offset.
///   3. Accumulate parent rotation and compute the child's position relative to the
///      parent's pivot point (not the part centre).
///   4. Return the final animation offset and total rotation for each entry.
/// </summary>
public sealed class JointPoseApplier
{
    /// <summary>
    /// The result of applying a pose to a single layout entry.
    /// These values are combined with the rest offset and facing angle at draw time.
    /// </summary>
    public readonly record struct AppliedPose(Vector2 AnimOffset, float AnimRotation, float AnimPitch, bool IsBackFacing = false);

    /// <summary>
    /// Applies the given animation pose to a list of layout entries, returning
    /// per-entry animation offsets and rotations with hierarchical pivot accumulation.
    /// </summary>
    /// <param name="pose">The animation pose (from the animation resolver).</param>
    /// <param name="layout">The rest layout entries for the creature.</param>
    /// <param name="constraints">Optional per-part-type joint constraints. When provided,
    /// each part's total rotation is clamped to the constraint's min/max range.</param>
    /// <returns>A dictionary keyed by (PartType, SideIndex) with the computed animation offset and rotation.</returns>
    public Dictionary<(BodyPartType, int), AppliedPose> Apply(
        AnimationPose pose,
        IReadOnlyList<LimbLayoutEntry> layout,
        IReadOnlyDictionary<BodyPartType, JointConstraint>? constraints = null)
    {
        var result = new Dictionary<(BodyPartType, int), AppliedPose>();

        if (layout == null || layout.Count == 0)
            return result;

        // Build a lookup for fast entry access by (PartType, SideIndex).
        var entryLookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>();
        foreach (var entry in layout)
        {
            var key = (entry.Part.PartType, entry.SideIndex);
            entryLookup.TryAdd(key, entry);
        }

        // Process entries in hierarchy order (roots first, then children).
        // Uses a breadth-first approach starting from the torso.
        var sorted = SortByHierarchyDepth(layout);

        foreach (var entry in sorted)
        {
            var key = (entry.Part.PartType, entry.SideIndex);

            // Look up this part's pose rotation and offset.
            // Multi-instance parts (Toe, Finger) can have many SideIndexes per side of the body,
            // but the clip only generates one track per canonical side (0 = left, 1 = right).
            // Fall back to the canonical side index so all toes/fingers on the same side
            // receive the same animation rather than staying stationary.
            float poseRotation = 0f;
            float poseOffsetX = 0f;
            float poseOffsetY = 0f;
            float posePitch = 0f;

            if (!pose.TryGetPartPose(entry.Part.PartType, entry.SideIndex, out var partPose))
            {
                int canonicalSide = entry.SideIndex % 2;
                pose.TryGetPartPose(entry.Part.PartType, canonicalSide, out partPose);
            }

            poseRotation = partPose.RotationRadians;
            poseOffsetX  = partPose.OffsetX;
            poseOffsetY  = partPose.OffsetY;
            posePitch    = partPose.PitchRadians;

            // Find parent's accumulated transform (if any).
            // Multi-instance parts (Toe under Foot, Finger under Hand) share the same parent limb
            // on a given side, but the parent was stored under its own SideIndex (e.g. Foot SideIndex=0
            // for the left foot). Fall back to canonical side if the exact key is not found.
            var parentType = LimbHierarchyRules.GetParentType(entry.Part.PartType);
            float parentAccumulatedRotation = 0f;
            Vector2 parentAccumulatedOffset = Vector2.Zero;

            if (parentType.HasValue)
            {
                var parentKey = (parentType.Value, entry.SideIndex);

                // For organs, inherit the parent's transform directly.
                if (entry.IsOrgan)
                {
                    parentKey = (entry.ParentPartType, entry.SideIndex);
                }

                if (!result.TryGetValue(parentKey, out var parentPose))
                {
                    // Fall back to canonical side (0 = left, 1 = right) for multi-instance parents.
                    var canonicalParentKey = (parentKey.Item1, entry.SideIndex % 2);
                    result.TryGetValue(canonicalParentKey, out parentPose);
                }

                if (result.TryGetValue(parentKey, out var resolvedParentPose))
                {
                    parentAccumulatedRotation = resolvedParentPose.AnimRotation;
                    parentAccumulatedOffset   = resolvedParentPose.AnimOffset;
                }
                else
                {
                    // Try canonical fallback for multi-instance parents (e.g. Foot side 0 for all left toes).
                    var canonicalParentKey = (parentKey.Item1, entry.SideIndex % 2);
                    if (result.TryGetValue(canonicalParentKey, out var canonicalParentPose))
                    {
                        parentAccumulatedRotation = canonicalParentPose.AnimRotation;
                        parentAccumulatedOffset   = canonicalParentPose.AnimOffset;
                    }
                }
            }

            // Compute the animation offset from pivot accumulation.
            // The pivot offset is where this part attaches to its parent.
            // When the parent rotates, the child's rest position shifts because
            // the attachment point sweeps through an arc.
            Vector2 pivotDisplacement = Vector2.Zero;

            if (parentType.HasValue && parentAccumulatedRotation != 0f)
            {
                // Vector from this part's pivot to its rest position (relative to parent).
                // When the parent rotates by parentAccumulatedRotation, this vector rotates too.
                var pivotToRest = entry.RestOffset - GetParentRestOffset(entryLookup, entry);
                var rotatedPivotToRest = RotateVector(pivotToRest, parentAccumulatedRotation);
                pivotDisplacement = rotatedPivotToRest - pivotToRest;
            }

            // If the parent is pitched (foreshortened), the child's attachment point
            // shifts along the parent's length axis. Scale the Y component of the
            // pivot-to-rest vector by cos(parentPitch) to approximate this.
            if (parentType.HasValue)
            {
                var parentKey = (parentType.Value, entry.SideIndex);
                if (entry.IsOrgan)
                    parentKey = (entry.ParentPartType, entry.SideIndex);

                float parentPitch = 0f;
                if (result.TryGetValue(parentKey, out var parentPoseForPitch))
                {
                    parentPitch = parentPoseForPitch.AnimPitch;
                }
                else
                {
                    var canonicalParentKey = (parentKey.Item1, entry.SideIndex % 2);
                    if (result.TryGetValue(canonicalParentKey, out var canonicalPP))
                        parentPitch = canonicalPP.AnimPitch;
                }

                if (parentPitch != 0f)
                {
                    var pivotToRest = entry.RestOffset - GetParentRestOffset(entryLookup, entry);
                    float pitchScale = MathF.Cos(MathF.Abs(parentPitch));
                    float yShift = pivotToRest.Y * (pitchScale - 1f);
                    pivotDisplacement += new Vector2(0f, yShift);
                }
            }

            // Total animation offset: parent offset cascades + pivot displacement + own offset
            var totalOffset = parentAccumulatedOffset + pivotDisplacement + new Vector2(poseOffsetX, poseOffsetY);

            // Clamp the LOCAL rotation only (relative to parent) so constraints represent
            // anatomical joint limits, not world-space orientation. Applying the clamp to the
            // accumulated rotation would prevent child parts from following their parent when
            // the parent rotates in the unconstrained direction (e.g. elbow limit of -6° would
            // stop the lower arm rotating left as soon as the upper arm passed -6° world-space).
            if (constraints is not null
                && constraints.TryGetValue(entry.Part.PartType, out var constraint))
            {
                poseRotation = constraint.Clamp(poseRotation);
            }

            // Total rotation: parent rotation cascades + clamped own rotation
            float totalRotation = parentAccumulatedRotation + poseRotation;

            result[key] = new AppliedPose(totalOffset, totalRotation, posePitch + entry.RestPitchRadians);
        }

        // Post-process arm chains: unified elevation projection.
        PostProcessArmElevation(result, entryLookup);

        return result;
    }

    // ── Arm elevation projection ─────────────────────────────────────────

    /// <summary>
    /// Arm chain part types in parent-to-child order.
    /// </summary>
    private static readonly BodyPartType[] ArmChainTypes =
    [
        BodyPartType.UpperArm,
        BodyPartType.LowerArm,
        BodyPartType.Hand,
        BodyPartType.Finger
    ];

    /// <summary>
    /// Reprojects arm chain parts using a unified elevation model.
    /// One elevation angle per arm (UpperArm <see cref="AppliedPose.AnimPitch"/> after hierarchy)
    /// controls position collapse toward the shoulder and visible height
    /// (stored as <see cref="AppliedPose.AnimPitch"/> for the renderer).
    ///
    /// Convention (radians):
    ///   0 — arm toward floor / collapsed; ±π/2 — horizontal in front (+) or behind (−); ±π — toward ceiling / collapsed.
    /// Negative elevation mirrors extension (chain projects opposite the forward half-space) so debug
    /// pitch-down and future clips can show limbs reaching through the back instead of clamping to "down."
    /// </summary>
    private static void PostProcessArmElevation(
        Dictionary<(BodyPartType, int), AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup)
    {
        // Collect all UpperArm side indexes.
        var upperArmKeys = new List<(BodyPartType, int)>();
        foreach (var key in result.Keys)
        {
            if (key.Item1 == BodyPartType.UpperArm)
                upperArmKeys.Add(key);
        }

        foreach (var uaKey in upperArmKeys)
        {
            int sideIndex = uaKey.Item2;

            if (!result.TryGetValue(uaKey, out var uaPose))
                continue;
            if (!entryLookup.TryGetValue(uaKey, out var uaEntry))
                continue;

            // Elevation is driven exclusively by AnimPitch.
            // AnimRotation controls compass direction (which way the arm points in the plane)
            // and must never affect how extended/foreshortened the arm is — those are
            // orthogonal degrees of freedom.
            float elevation = uaPose.AnimPitch;
            elevation = Math.Clamp(elevation, -MathF.PI, MathF.PI);

            // |sin| gives full extension at ±π/2 (horizontal front / horizontal back); 0 at 0 and ±π.
            float projScale = MathF.Abs(MathF.Sin(elevation));
            // foreshortPitch drives renderer height scaling via cos(pitch).
            // Mirrors symmetrically through horizontal (|elevation| = π/2):
            //   0 → π/2 (floor, fully collapsed), π/2 → 0 (horizontal, full height), π → π/2 (ceiling, fully collapsed).
            // Formula: |π/2 - |elevation|| is correct for the full [−π, π] range.
            float foreshortPitch = MathF.Abs(MathF.PI / 2f - MathF.Abs(elevation));

            // Forward half-space (+elevation): extend along chainDir. Behind (−elevation): opposite depth.
            float depthSign = elevation < 0f ? -1f : 1f;
            bool isBackFacing = elevation < 0f;

            // Shoulder point: top of the UpperArm at rest (attachment to torso).
            var shoulderOffset = uaEntry.RestOffset - new Vector2(0f, uaEntry.NormSize.Y * 0.5f);

            // Direction the arm extends when raised: follows the rotation vector.
            float rot = uaPose.AnimRotation;
            var chainDir = new Vector2(MathF.Sin(rot), -MathF.Cos(rot));

            // Perpendicular to the chain direction — used to preserve lateral spread (e.g. finger positions).
            var perpDir = new Vector2(MathF.Cos(rot), MathF.Sin(rot));

            // Reproject each arm chain part for this side.
            // Fingers use higher sideIndexes for extra fingers on the same hand (e.g. 0,2,4 = left;
            // 1,3,5 = right), so they must be collected by side parity rather than exact sideIndex match.
            foreach (var partType in ArmChainTypes)
            {
                // Build the list of keys to reproject for this chain segment.
                // For non-finger parts there is always exactly one entry per side.
                // For fingers, collect every entry whose sideIndex parity matches this arm's side.
                IEnumerable<(BodyPartType, int)> partKeys;
                if (partType == BodyPartType.Finger)
                {
                    int sideParity = sideIndex % 2;
                    var fingerKeys = new List<(BodyPartType, int)>();
                    foreach (var k in result.Keys)
                    {
                        if (k.Item1 == BodyPartType.Finger && k.Item2 % 2 == sideParity)
                            fingerKeys.Add(k);
                    }
                    partKeys = fingerKeys;
                }
                else
                {
                    partKeys = [(partType, sideIndex)];
                }

                foreach (var partKey in partKeys)
                {
                    if (!result.TryGetValue(partKey, out var partPose))
                        continue;
                    if (!entryLookup.TryGetValue(partKey, out var partEntry))
                        continue;

                    // Along-chain distance: use only the Y component (downward along the arm at rest).
                    // Using the full vector magnitude would inflate the distance for parts with lateral
                    // offsets (e.g. fingers spread across the hand), causing them to scatter when
                    // the arm rotates because each gets a different effective chain length.
                    float yDist = partEntry.RestOffset.Y - shoulderOffset.Y;

                    // Lateral offset from the upper arm centre (e.g. inboard alignment, finger spread).
                    // Carried perpendicular to the arm direction so it rotates with the arm correctly
                    // rather than always being applied as a flat horizontal correction.
                    float lateralOffset = partEntry.RestOffset.X - uaEntry.RestOffset.X;

                    // Projected position along the arm axis + perpendicular lateral spread.
                    var projectedOffset = shoulderOffset
                                          + chainDir * (yDist * projScale * depthSign)
                                          + perpDir * lateralOffset;

                    // The animation offset = projected position minus rest position
                    // (renderer adds RestOffset + AnimOffset, so AnimOffset = projected - rest)
                    var newAnimOffset = projectedOffset - partEntry.RestOffset;

                    result[partKey] = new AppliedPose(newAnimOffset, partPose.AnimRotation, foreshortPitch, isBackFacing);
                }
            }

            // Shoulder cap: stays at rest position, inverse foreshortening.
            // At rest (elevation=0) shoulder is fully visible (pitch=0).
            // Capped at arccos(0.8) so the shoulder never shrinks below 80% of its height.
            const float MaxShoulderPitch = 0.6435f; // arccos(0.8) ≈ 0.6435 rad
            var shoulderKey = (BodyPartType.Shoulder, sideIndex);
            if (result.TryGetValue(shoulderKey, out var shPose))
            {
                float shoulderPitch = MathF.Min(MathF.Abs(elevation), MaxShoulderPitch);
                result[shoulderKey] = new AppliedPose(shPose.AnimOffset, shPose.AnimRotation, shoulderPitch, isBackFacing);
            }
        }
    }

    /// <summary>
    /// Gets the rest offset of the parent entry for a given entry.
    /// Falls back to Vector2.Zero if the parent is not found.
    /// </summary>
    private static Vector2 GetParentRestOffset(
        Dictionary<(BodyPartType, int), LimbLayoutEntry> lookup,
        LimbLayoutEntry entry)
    {
        var parentType = LimbHierarchyRules.GetParentType(entry.Part.PartType);
        if (parentType.HasValue)
        {
            var parentKey = (parentType.Value, entry.SideIndex);
            if (lookup.TryGetValue(parentKey, out var parentEntry))
                return parentEntry.RestOffset;

            // Canonical-side fallback for multi-instance children (e.g. Toe side 3 -> Foot side 1).
            var canonicalParentKey = (parentType.Value, entry.SideIndex % 2);
            if (lookup.TryGetValue(canonicalParentKey, out var canonicalParentEntry))
                return canonicalParentEntry.RestOffset;
        }
        return Vector2.Zero;
    }

    /// <summary>
    /// Sorts layout entries by hierarchy depth (roots first, then children).
    /// Torso is always depth 0. Each child is one deeper than its parent.
    /// </summary>
    private static List<LimbLayoutEntry> SortByHierarchyDepth(IReadOnlyList<LimbLayoutEntry> layout)
    {
        var depthMap = new Dictionary<BodyPartType, int>();
        ComputeDepth(BodyPartType.Torso, 0, depthMap);

        var sorted = new List<LimbLayoutEntry>(layout);
        sorted.Sort((a, b) =>
        {
            int depthA = depthMap.GetValueOrDefault(a.Part.PartType, 100);
            int depthB = depthMap.GetValueOrDefault(b.Part.PartType, 100);

            // Organs have the depth of their container + 1
            if (a.IsOrgan) depthA = depthMap.GetValueOrDefault(a.ParentPartType, 99) + 1;
            if (b.IsOrgan) depthB = depthMap.GetValueOrDefault(b.ParentPartType, 99) + 1;

            return depthA.CompareTo(depthB);
        });
        return sorted;
    }

    private static void ComputeDepth(BodyPartType partType, int depth, Dictionary<BodyPartType, int> depthMap)
    {
        depthMap[partType] = depth;
        foreach (var child in LimbHierarchyRules.GetChildTypes(partType))
        {
            ComputeDepth(child, depth + 1, depthMap);
        }
    }

    private static Vector2 RotateVector(Vector2 v, float angle)
    {
        float cos = MathF.Cos(angle);
        float sin = MathF.Sin(angle);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }
}

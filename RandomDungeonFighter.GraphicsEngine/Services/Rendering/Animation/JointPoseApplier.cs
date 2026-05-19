using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;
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
    /// <param name="ArmChainForwardDepth">
    /// Accumulated depth of the entire parent arm chain toward the facing direction (normalised body units).
    /// Each pitched parent segment contributes <c>|pivotToRest.Y| * sin(pitch)</c>.
    /// Used by <see cref="CreatureLimbRenderer"/> to shift held weapons toward the wall during a mining swing.
    /// Zero for all non-arm parts and when no pitch is applied.
    /// </param>
    /// <param name="ArmChainPitchSum">
    /// Sum of all parent <see cref="AnimPitch"/> values up the arm chain (radians).
    /// Stored for diagnostic and potential future use. Note: weapon foreshortening in
    /// <see cref="CreatureLimbRenderer"/> uses <see cref="AnimPitch"/> (the Hand's own pitch)
    /// rather than this sum, because arm-segment pitch values represent absolute screen-space
    /// angles rather than relative rotations that stack.
    /// Zero when no parent in the chain has pitch.
    /// </param>
    public readonly record struct AppliedPose(Vector2 AnimOffset, float AnimRotation, float AnimPitch, bool IsBackFacing = false, float AnimYaw = 0f, float AnimRoll = 0f, float ArmChainForwardDepth = 0f, float ArmChainPitchSum = 0f);

    private readonly IReadOnlyList<IForeshorteningStrategy> _strategies;

    /// <summary>
    /// Creates a pose applier with the foreshortening strategies for the given body plan.
    /// </summary>
    public JointPoseApplier(BodyPlan bodyPlan = BodyPlan.Humanoid)
    {
        _strategies = ForeshorteningStrategyFactory.Create(bodyPlan);
    }

    /// <summary>
    /// Creates a pose applier with an explicit set of foreshortening strategies.
    /// </summary>
    public JointPoseApplier(IReadOnlyList<IForeshorteningStrategy> strategies)
    {
        _strategies = strategies ?? Array.Empty<IForeshorteningStrategy>();
    }

    /// <summary>
    /// Applies the given animation pose to a list of layout entries, returning
    /// per-entry animation offsets, rotations, and the whole-body offset computed
    /// by the leg strategy when bilateral leg pitch shifts the creature's position.
    /// </summary>
    /// <param name="pose">The animation pose (from the animation resolver).</param>
    /// <param name="layout">The rest layout entries for the creature.</param>
    /// <param name="groundContactProvider">
    /// Optional provider for per-leg ground-contact state. When null, both legs are
    /// assumed fully grounded (default standing behaviour).
    /// </param>
    /// <param name="constraints">Optional per-part-type joint constraints.</param>
    /// <param name="orientation">Whole-body orientation (Standing, Prone, Supine).</param>
    /// <param name="applyLegPlantBodyShift">
    /// When true, leg foreshortening may shift the whole-body draw anchor from planted feet.
    /// Leave false for a fixed torso during leg pitch (default gameplay and limb inspector).
    /// </param>
    /// <param name="weaponHandGripRotationsBySideIndex">
    /// Per-hand grip yaw from Core (<see cref="RandomDungeonFighter.CoreGameEngine.Physical.CreatureEntity"/>).
    /// Applied only to <see cref="BodyPartType.Hand"/> entries so held weapons follow hand orientation.
    /// </param>
    /// <param name="weaponHandGripPitchesBySideIndex">
    /// Per-hand palm pitch from Core. Applied only to <see cref="BodyPartType.Hand"/> for limb visuals.
    /// </param>
    public PoseApplicationResult Apply(
        AnimationPose pose,
        IReadOnlyList<LimbLayoutEntry> layout,
        IGroundContactProvider? groundContactProvider = null,
        IReadOnlyDictionary<BodyPartType, JointConstraint>? constraints = null,
        BodyOrientation orientation = BodyOrientation.Standing,
        bool applyLegPlantBodyShift = false,
        IReadOnlyDictionary<int, float>? weaponHandGripRotationsBySideIndex = null,
        IReadOnlyDictionary<int, float>? weaponHandGripPitchesBySideIndex = null)
    {
        var result = new Dictionary<(BodyPartType, int), AppliedPose>();

        if (layout == null || layout.Count == 0)
            return new PoseApplicationResult(result, Vector2.Zero);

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
            float poseYaw = 0f;
            float poseRoll = 0f;

            if (!pose.TryGetPartPose(entry.Part.PartType, entry.SideIndex, out var partPose))
            {
                int canonicalSide = entry.SideIndex % 2;
                pose.TryGetPartPose(entry.Part.PartType, canonicalSide, out partPose);
            }

            poseRotation = partPose.RotationRadians;
            poseOffsetX  = partPose.OffsetX;
            poseOffsetY  = partPose.OffsetY;
            posePitch    = partPose.PitchRadians;
            poseYaw      = partPose.YawRadians;
            poseRoll     = partPose.RollRadians;

            // Find parent's accumulated transform (if any).
            // Multi-instance parts (Toe under Foot, Finger under Hand) share the same parent limb
            // on a given side, but the parent was stored under its own SideIndex (e.g. Foot SideIndex=0
            // for the left foot). Fall back to canonical side if the exact key is not found.
            var parentType = LimbHierarchyRules.GetParentType(entry.Part.PartType);
            float parentAccumulatedRotation = 0f;
            Vector2 parentAccumulatedOffset = Vector2.Zero;

            if (parentType.HasValue)
            {
                var parentKey = entry.IsOrgan
                    ? (entry.ParentPartType, entry.SideIndex)
                    : ResolveHierarchyParentKey(parentType.Value, entry, entryLookup);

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
                var parentKey = entry.IsOrgan
                    ? (entry.ParentPartType, entry.SideIndex)
                    : ResolveHierarchyParentKey(parentType.Value, entry, entryLookup);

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

            // Accumulate forward depth from the parent arm chain.
            // Each pitched parent segment contributes |pivotToRest.Y| * sin(pitch) toward the
            // facing direction — this is the component that shifts the held weapon toward the wall.
            float parentForwardDepth = 0f;
            if (parentType.HasValue)
            {
                var parentKey = entry.IsOrgan
                    ? (entry.ParentPartType, entry.SideIndex)
                    : ResolveHierarchyParentKey(parentType.Value, entry, entryLookup);

                float parentPitch = 0f;
                if (result.TryGetValue(parentKey, out var parentPoseForDepth))
                {
                    parentPitch = parentPoseForDepth.AnimPitch;
                    parentForwardDepth = parentPoseForDepth.ArmChainForwardDepth;
                }
                else
                {
                    var canonicalParentKey = (parentKey.Item1, entry.SideIndex % 2);
                    if (result.TryGetValue(canonicalParentKey, out var canonicalPD))
                    {
                        parentPitch = canonicalPD.AnimPitch;
                        parentForwardDepth = canonicalPD.ArmChainForwardDepth;
                    }
                }

                if (parentPitch != 0f)
                {
                    var pivotToRestForDepth = entry.RestOffset - GetParentRestOffset(entryLookup, entry);
                    // sin(pitch) * |segment length| gives the forward (toward-wall) contribution.
                    // Sign matches pitch direction: positive pitch = forward swing.
                    parentForwardDepth += MathF.Abs(pivotToRestForDepth.Y) * MathF.Sin(parentPitch);
                }
            }

            // Compute the sum of all parent pitches in the arm chain.
            // Used directly for weapon foreshortening: weaponHeightScale = cos(ArmChainPitchSum).
            // This is more accurate than deriving it from ArmChainForwardDepth / refArmLength
            // because it is independent of arm segment proportions.
            float armChainPitchSum = 0f;
            if (parentType.HasValue)
            {
                var parentKeyForPitchSum = entry.IsOrgan
                    ? (entry.ParentPartType, entry.SideIndex)
                    : ResolveHierarchyParentKey(parentType.Value, entry, entryLookup);

                if (result.TryGetValue(parentKeyForPitchSum, out var ppForSum))
                    armChainPitchSum = ppForSum.ArmChainPitchSum + ppForSum.AnimPitch;
                else
                {
                    var canonicalKey = (parentKeyForPitchSum.Item1, entry.SideIndex % 2);
                    if (result.TryGetValue(canonicalKey, out var cpForSum))
                        armChainPitchSum = cpForSum.ArmChainPitchSum + cpForSum.AnimPitch;
                }
            }

            // Clamp the LOCAL rotation only (relative to parent) so constraints represent
            // anatomical joint limits, not world-space orientation. Applying the clamp to the
            // accumulated rotation would prevent child parts from following their parent when
            // the parent rotates in the unconstrained direction (e.g. elbow limit of -6° would
            // stop the lower arm rotating left as soon as the upper arm passed -6° world-space).
            if (constraints is not null
                && constraints.TryGetValue(entry.Part.PartType, out var constraint))
            {
                poseRotation = constraint.Clamp(poseRotation);
                poseYaw = constraint.ClampYaw(poseYaw);
                posePitch = constraint.ClampPitch(posePitch);
                poseRoll = constraint.ClampRoll(poseRoll);
            }

            float handGripRotation = 0f;
            if (entry.Part.PartType == BodyPartType.Hand
                && weaponHandGripRotationsBySideIndex is not null
                && weaponHandGripRotationsBySideIndex.TryGetValue(entry.SideIndex, out var gripRot))
                handGripRotation = gripRot;

            float handGripPitch = 0f;
            if (entry.Part.PartType == BodyPartType.Hand
                && weaponHandGripPitchesBySideIndex is not null
                && weaponHandGripPitchesBySideIndex.TryGetValue(entry.SideIndex, out var gripPitch))
                handGripPitch = gripPitch;

            // Total rotation: parent rotation cascades + clamped own rotation + Core hand grip yaw
            float totalRotation = parentAccumulatedRotation + poseRotation + handGripRotation;

            result[key] = new AppliedPose(
                totalOffset,
                totalRotation,
                posePitch + entry.RestPitchRadians + handGripPitch,
                AnimYaw: poseYaw,
                AnimRoll: poseRoll,
                ArmChainForwardDepth: parentForwardDepth,
                ArmChainPitchSum: armChainPitchSum);
        }

        // Build ground-contact info by sampling UpperLeg elevations from the result.
        var legElevations = new List<LegElevationSample>();
        foreach (var kvp in result)
        {
            if (kvp.Key.Item1 == BodyPartType.UpperLeg)
                legElevations.Add(new LegElevationSample(kvp.Key.Item2, kvp.Value.AnimPitch));
        }

        var groundContact = groundContactProvider?.GetGroundContact(legElevations)
                            ?? GroundContactInfo.FullyGrounded;

        var context = new ForeshorteningContext(groundContact, orientation, applyLegPlantBodyShift);

        // Post-process: run all foreshortening strategies with context.
        foreach (var strategy in _strategies)
        {
            strategy.PostProcess(result, entryLookup, context);
        }

        return new PoseApplicationResult(result, context.BodyOffset);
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
            var parentKey = ResolveHierarchyParentKey(parentType.Value, entry, lookup);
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
    /// Maps a child layout entry to the parent key used in pose/lookup dictionaries.
    /// Paired head features (ears at SideIndex 0 and 1) attach to the same head instance,
    /// which is usually stored as <see cref="BodyPartType.Head"/> with SideIndex 0 only.
    /// Without this, the right ear would not inherit head rotation.
    /// </summary>
    private static (BodyPartType, int) ResolveHierarchyParentKey(
        BodyPartType parentPartType,
        LimbLayoutEntry childEntry,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup)
    {
        return ResolveHierarchyParentKey(parentPartType, childEntry.SideIndex, entryLookup);
    }

    private static (BodyPartType, int) ResolveHierarchyParentKey(
        BodyPartType parentPartType,
        int childSideIndex,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup)
    {
        var direct = (parentPartType, childSideIndex);
        if (entryLookup.ContainsKey(direct))
            return direct;

        if (parentPartType == BodyPartType.Head)
        {
            if (entryLookup.ContainsKey((BodyPartType.Head, 0)))
                return (BodyPartType.Head, 0);

            foreach (var key in entryLookup.Keys)
            {
                if (key.Item1 == BodyPartType.Head)
                    return key;
            }
        }

        return (parentPartType, childSideIndex % 2);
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

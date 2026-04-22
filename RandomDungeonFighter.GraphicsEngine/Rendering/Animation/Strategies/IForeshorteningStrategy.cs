using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

/// <summary>
/// A post-process pass that reprojects a set of body parts after the base
/// hierarchical pose has been applied. Each strategy owns one "chain family"
/// (e.g. arms, legs, torso) and mutates the <see cref="JointPoseApplier.AppliedPose"/>
/// entries in place.
/// </summary>
public interface IForeshorteningStrategy
{
    /// <summary>
    /// Post-processes the applied poses for all parts this strategy is responsible for.
    /// Called once per frame after <see cref="JointPoseApplier.Apply"/> has computed
    /// the base hierarchical transforms.
    /// </summary>
    /// <param name="result">The mutable pose dictionary keyed by (PartType, SideIndex).
    /// The strategy should read and overwrite entries it owns.</param>
    /// <param name="entryLookup">Rest-layout lookup for computing anchors, sizes, and offsets.</param>
    void PostProcess(
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup);

    /// <summary>
    /// Context-aware post-process overload. Provides ground-contact state and body
    /// orientation so strategies can apply body-offset shifts and Prone/Supine rendering.
    /// </summary>
    /// <remarks>
    /// Default implementation delegates to the context-free overload so existing
    /// strategies (Torso, Head, Arm, Wing, Tail) require no changes.
    /// Override in <see cref="LegForeshorteningStrategy"/> (and others that need context).
    /// </remarks>
    void PostProcess(
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> entryLookup,
        ForeshorteningContext context)
        => PostProcess(result, entryLookup);
}

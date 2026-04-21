using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation;

/// <summary>
/// Immutable context passed to every <see cref="Strategies.IForeshorteningStrategy"/>
/// post-process call. Carries ground-contact state and body orientation so
/// strategies can adjust behaviour (body shift, prone rendering) without
/// querying game state directly.
/// </summary>
public sealed class ForeshorteningContext
{
    /// <summary>
    /// Ground-contact state for each leg, determined by the current pose and
    /// game jump state. Strategies use this to decide whether leg pitch should
    /// shift the whole body.
    /// </summary>
    public GroundContactInfo GroundContact { get; }

    /// <summary>
    /// Whole-body orientation (Standing, Prone, Supine).
    /// When not <see cref="BodyOrientation.Standing"/> foreshortening strategies
    /// disable pitch compression so the creature renders flat in the camera plane.
    /// </summary>
    public BodyOrientation Orientation { get; }

    /// <summary>
    /// When true, <see cref="Strategies.LegForeshorteningStrategy"/> may write
    /// <see cref="BodyOffset"/> from bilateral planted-foot displacement.
    /// Default is false so the torso anchor stays fixed during normal play and limb inspection.
    /// </summary>
    public bool ApplyLegPlantBodyShift { get; }

    /// <summary>
    /// Body-space offset (normalised units, torso width = 1.0) accumulated by the
    /// leg strategy when bilateral leg pitch shifts the creature's position.
    /// Initially <see cref="Vector2.Zero"/>; written by <see cref="Strategies.LegForeshorteningStrategy"/>.
    /// Read by <see cref="JointPoseApplier"/> to populate <see cref="PoseApplicationResult.BodyOffset"/>.
    /// </summary>
    public Vector2 BodyOffset { get; set; }

    public ForeshorteningContext(
        GroundContactInfo groundContact,
        BodyOrientation orientation = BodyOrientation.Standing,
        bool applyLegPlantBodyShift = false)
    {
        GroundContact = groundContact;
        Orientation = orientation;
        ApplyLegPlantBodyShift = applyLegPlantBodyShift;
        BodyOffset = Vector2.Zero;
    }
}

using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

/// <summary>
/// Computed layout data for a single body part in the per-limb rendering system.
/// All spatial values are normalised so that torso width = 1.0.
/// Converted to screen pixels at draw time.
/// </summary>
public sealed class LimbLayoutEntry
{
    /// <summary>Reference to the underlying body part.</summary>
    public BodyPartComponent Part { get; init; } = null!;

    /// <summary>Normalised offset from creature centre (torso width = 1.0).</summary>
    public Vector2 RestOffset { get; set; }

    /// <summary>Normalised draw size (width, height relative to torso width).</summary>
    public Vector2 NormSize { get; set; }

    /// <summary>
    /// Normalised limb length (part.Height / torsoW) for arm-chain parts.
    /// Used to lerp the visible Y dimension from the cross-section (NormSize.Y = Depth)
    /// at rest to the full length (NormHeight = Height) when extended.
    /// Feet: ankle rise (Height / torsoW) while <see cref="NormSize"/> holds Width × Depth footprint.
    /// Zero when unused.
    /// </summary>
    public float NormHeight { get; set; }

    /// <summary>
    /// Normalised offset from the part centre to the joint attachment point
    /// (where this part connects to its parent). Used by the articulated pose
    /// applier to compute hierarchical pivot accumulation. Defaults to (0, 0)
    /// which means the joint is at the part centre.
    /// </summary>
    public Vector2 PivotOffset { get; set; }

    /// <summary>Base draw order. 0 = furthest back; higher = on top.</summary>
    public int DrawOrder { get; set; }

    /// <summary>
    /// Rest pitch in radians for top-down foreshortening. Parts pointing into the
    /// floor (e.g. arms hanging down) have a rest pitch of π/2, which shrinks their
    /// visible height via cos(pitch). Defaults to 0 (fully in-plane).
    /// </summary>
    public float RestPitchRadians { get; set; }

    /// <summary>The parent part type this limb chains from for animation propagation.</summary>
    public BodyPartType ParentPartType { get; set; }

    /// <summary>Which side of the body this part is on (copied from Part.SideIndex).</summary>
    public int SideIndex { get; set; }

    /// <summary>True when this part is an internal organ.</summary>
    public bool IsOrgan { get; set; }

    /// <summary>
    /// True when this part is on the left side.
    /// Convention: even SideIndex (0, 2, 4...) = left. Odd (1, 3, 5...) = right.
    /// </summary>
    public bool IsLeftSide => SideIndex % 2 == 0;
}

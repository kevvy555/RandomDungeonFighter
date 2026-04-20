namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// Describes the whole-body orientation of a creature in the top-down projection.
/// Used by foreshortening strategies to adjust how sprites are compressed and
/// positioned based on whether the creature is standing, lying down, etc.
/// </summary>
public enum BodyOrientation
{
    /// <summary>
    /// Normal upright stance. Foreshortening compresses leg and arm sprites
    /// according to elevation angle. This is the default for all walking/combat states.
    /// </summary>
    Standing,

    /// <summary>
    /// Creature is lying face-down (e.g. dead, knocked prone).
    /// In a top-down view the body is in the camera plane, so foreshortening is
    /// removed entirely — all parts render at full size with limbs spread outward.
    /// </summary>
    Prone,

    /// <summary>
    /// Creature is lying face-up (e.g. stunned, unconscious).
    /// Same zero-foreshortening rendering as <see cref="Prone"/> but the
    /// front-face sprites are visible from above instead of the back-face.
    /// </summary>
    Supine,
}

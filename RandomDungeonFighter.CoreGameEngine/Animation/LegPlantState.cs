namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// Describes the ground-contact state of a single leg.
/// </summary>
public enum LegPlantState
{
    /// <summary>
    /// The foot is on the ground and supports the body's weight.
    /// Both-legs-planted drives whole-body position shifts when the legs pitch.
    /// </summary>
    Planted,

    /// <summary>
    /// The foot is off the ground but the creature has at least one planted leg.
    /// Pitched motion on a single lifted leg does not shift the whole body.
    /// </summary>
    Lifted,

    /// <summary>
    /// The creature is airborne — no foot is in contact with the ground.
    /// No leg pitch affects the body's world position.
    /// </summary>
    Airborne,
}

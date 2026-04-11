namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Describes what a specific body part type can wear or hold for a given species.
/// One entry per body part type that has any wear/hold capability.
/// </summary>
public sealed class BodyPartWearCapability
{
    /// <summary>Whether this body part can wear equipment (armour, clothing).</summary>
    public bool CanWear { get; set; }

    /// <summary>Whether this body part can hold items (hands).</summary>
    public bool CanHold { get; set; }

    /// <summary>
    /// Maximum number of concurrent wear slots on this body part.
    /// Configurable per species; default is 6.
    /// </summary>
    public int MaxWearSlots { get; set; } = 6;

    /// <summary>
    /// Maximum rings per finger body part. Only meaningful when the
    /// body part type is Finger. Default 1.
    /// </summary>
    public int MaxRings { get; set; } = 1;
}

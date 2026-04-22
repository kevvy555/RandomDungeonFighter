namespace RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// The severity of a wound on a body part.
/// Drives bleed rate and, in future phases, movement/ability penalties.
/// </summary>
public enum WoundSeverity
{
    None = 0,
    Scratch = 1,
    Cut = 2,
    DeepWound = 3,
    Severed = 4
}

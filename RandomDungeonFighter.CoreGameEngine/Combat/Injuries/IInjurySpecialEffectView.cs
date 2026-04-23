namespace RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

/// <summary>
/// Minimal read surface for pipeline injury rows when applying reactive special effects.
/// </summary>
public interface IInjurySpecialEffectView
{
    string? SpecialEffect { get; }
}

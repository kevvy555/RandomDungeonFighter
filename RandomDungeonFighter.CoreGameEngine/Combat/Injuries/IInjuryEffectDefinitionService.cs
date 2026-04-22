namespace RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

/// <summary>
/// Read-only service for looking up species injury-effect definitions.
/// Backed by JSON files loaded eagerly at startup.
/// Returns <see langword="null"/> when no definition is registered for a species,
/// which causes <see cref="InjuryEffectService"/> to produce no penalties.
/// </summary>
public interface IInjuryEffectDefinitionService
{
    /// <summary>Returns the injury-effect definition for the given species, or null if not found.</summary>
    InjuryEffectDefinition? GetDefinition(string speciesId);
}

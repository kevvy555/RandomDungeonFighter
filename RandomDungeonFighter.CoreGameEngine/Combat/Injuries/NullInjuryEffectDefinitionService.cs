namespace RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

/// <summary>
/// Null-object implementation of <see cref="IInjuryEffectDefinitionService"/>.
/// Returns <see langword="null"/> for all lookups — no injury-effect penalties are applied.
/// Used until species-specific injury definitions are loaded from data files.
/// </summary>
public sealed class NullInjuryEffectDefinitionService : IInjuryEffectDefinitionService
{
    public InjuryEffectDefinition? GetDefinition(string speciesId) => null;
}

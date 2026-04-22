using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Read-only service for looking up species definitions.
/// Backed by JSON files loaded eagerly at startup.
/// </summary>
public interface ISpeciesDefinitionService
{
    /// <summary>Returns the definition for the given species, or null if not found.</summary>
    SpeciesDefinition? GetDefinition(string speciesId);

    /// <summary>Returns all registered species definitions.</summary>
    IReadOnlyList<SpeciesDefinition> GetAll();

    /// <summary>Returns true if a species with the given id is registered.</summary>
    bool Exists(string speciesId);
}

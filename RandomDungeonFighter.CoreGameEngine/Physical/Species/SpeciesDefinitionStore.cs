using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// In-memory store for species definitions, combat profiles, and spawn profiles.
/// Populated at startup (or via <see cref="Register"/> calls) and queried by species ID.
/// </summary>
public sealed class SpeciesDefinitionStore
{
    private readonly Dictionary<string, SpeciesDefinition>    _definitions    = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SpeciesCombatProfile> _combatProfiles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SpeciesSpawnProfile>  _spawnProfiles  = new(StringComparer.Ordinal);

    // ── Registration ─────────────────────────────────────────────────────

    /// <summary>Registers a species definition (overwrites any existing entry for the same ID).</summary>
    public void Register(SpeciesDefinition definition)
        => _definitions[definition.SpeciesId] = definition;

    /// <summary>Registers a combat profile (overwrites any existing entry for the same ID).</summary>
    public void Register(SpeciesCombatProfile profile)
        => _combatProfiles[profile.SpeciesId] = profile;

    /// <summary>Registers a spawn profile (overwrites any existing entry for the same ID).</summary>
    public void Register(SpeciesSpawnProfile profile)
        => _spawnProfiles[profile.SpeciesId] = profile;

    // ── Queries ──────────────────────────────────────────────────────────

    /// <summary>Returns the body definition for the given species ID.</summary>
    /// <exception cref="KeyNotFoundException">Thrown when the species ID is not registered.</exception>
    public SpeciesDefinition GetSpecies(string speciesId)
        => _definitions.TryGetValue(speciesId, out var def)
            ? def
            : throw new KeyNotFoundException($"No SpeciesDefinition registered for '{speciesId}'.");

    /// <summary>Returns the combat profile for the given species ID.</summary>
    /// <exception cref="KeyNotFoundException">Thrown when the species ID is not registered.</exception>
    public SpeciesCombatProfile GetCombatProfile(string speciesId)
        => _combatProfiles.TryGetValue(speciesId, out var profile)
            ? profile
            : throw new KeyNotFoundException($"No SpeciesCombatProfile registered for '{speciesId}'.");

    /// <summary>Returns the spawn profile for the given species ID.</summary>
    /// <exception cref="KeyNotFoundException">Thrown when the species ID is not registered.</exception>
    public SpeciesSpawnProfile GetSpawnProfile(string speciesId)
        => _spawnProfiles.TryGetValue(speciesId, out var profile)
            ? profile
            : throw new KeyNotFoundException($"No SpeciesSpawnProfile registered for '{speciesId}'.");

    /// <summary>Returns true if a species definition is registered for the given ID.</summary>
    public bool HasSpecies(string speciesId) => _definitions.ContainsKey(speciesId);

    /// <summary>All registered species definitions.</summary>
    public IReadOnlyCollection<SpeciesDefinition> AllSpecies => _definitions.Values;
}

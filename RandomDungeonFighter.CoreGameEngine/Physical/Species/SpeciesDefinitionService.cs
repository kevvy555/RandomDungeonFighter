using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Loads species definitions from JSON files in a <c>species/</c> subfolder,
/// validates coherence, and caches them in memory as read-only reference data.
/// Designed for eager registration at startup (Q57). Fail-fast on invalid data (S6/R27).
/// </summary>
public sealed class SpeciesDefinitionService : ISpeciesDefinitionService
{
    private readonly Dictionary<string, SpeciesDefinition> _definitions = new(StringComparer.Ordinal);
    private readonly SpeciesDefinitionStore _store;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    /// <summary>
    /// Creates the service and optionally loads species JSON files from disk.
    /// Pass a valid <paramref name="speciesDataPath"/> to load from the
    /// <c>species/</c> subfolder; pass null or empty to skip file loading.
    /// </summary>
    public SpeciesDefinitionService(SpeciesDefinitionStore store, string? speciesDataPath = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));

        // Seed from existing store registrations (backward-compatible)
        foreach (var def in _store.AllSpecies)
            _definitions[def.SpeciesId] = def;

        // Load from JSON files if a path is provided
        if (!string.IsNullOrWhiteSpace(speciesDataPath) && Directory.Exists(speciesDataPath))
            LoadFromDirectory(speciesDataPath);
    }

    /// <inheritdoc />
    public SpeciesDefinition? GetDefinition(string speciesId) =>
        _definitions.TryGetValue(speciesId, out var def) ? def : null;

    /// <inheritdoc />
    public IReadOnlyList<SpeciesDefinition> GetAll() =>
        _definitions.Values.ToList().AsReadOnly();

    /// <inheritdoc />
    public bool Exists(string speciesId) =>
        _definitions.ContainsKey(speciesId);

    /// <summary>
    /// Manually registers a species definition (e.g. from code or tests).
    /// Validates coherence before caching.
    /// </summary>
    public void Register(SpeciesDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        SpeciesDataValidator.Validate(definition);
        _definitions[definition.SpeciesId] = definition;
        _store.Register(definition);
    }

    private void LoadFromDirectory(string path)
    {
        foreach (var file in Directory.EnumerateFiles(path, "*.json"))
        {
            try
            {
                var json = File.ReadAllText(file);
                var def = JsonSerializer.Deserialize<SpeciesDefinition>(json, JsonOptions);
                if (def == null)
                    throw new InvalidOperationException($"Deserialization returned null for '{file}'.");

                SpeciesDataValidator.Validate(def);
                _definitions[def.SpeciesId] = def;
                _store.Register(def);

                System.Diagnostics.Debug.WriteLine($"SpeciesDefinitionService: Loaded species '{def.SpeciesId}' from '{file}'.");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Failed to load species definition from '{file}': {ex.Message}", ex);
            }
        }
    }
}

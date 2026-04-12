using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

/// <summary>
/// Loads per-species injury-effect definitions from JSON files in a data directory
/// and caches them for fast lookup. Mirrors the pattern used by
/// <see cref="RandomDungeonFighter.CoreGameEngine.Physical.Species.SpeciesDefinitionService"/>.
/// <para>
/// Falls back to a "generic" definition when no species-specific entry is found.
/// Returns <see langword="null"/> only when neither the requested species nor "generic" is registered.
/// </para>
/// </summary>
public sealed class InjuryEffectDefinitionService : IInjuryEffectDefinitionService
{
    private readonly Dictionary<string, InjuryEffectDefinition> _definitions =
        new(StringComparer.OrdinalIgnoreCase);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    /// <summary>
    /// Creates the service and loads JSON files from <paramref name="dataPath"/>.
    /// Pass <see langword="null"/> or an empty string to skip file loading (e.g. in tests).
    /// </summary>
    public InjuryEffectDefinitionService(string? dataPath = null)
    {
        if (!string.IsNullOrWhiteSpace(dataPath) && Directory.Exists(dataPath))
            LoadFromDirectory(dataPath);
    }

    /// <inheritdoc />
    public InjuryEffectDefinition? GetDefinition(string speciesId)
    {
        if (_definitions.TryGetValue(speciesId, out var def))
            return def;

        // Fallback to generic
        if (_definitions.TryGetValue("generic", out var generic))
            return generic;

        return null;
    }

    /// <summary>
    /// Manually registers a definition (e.g. from tests or code-seeded data).
    /// Overwrites any previously registered entry for the same species.
    /// </summary>
    public void Register(InjuryEffectDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        _definitions[definition.SpeciesId] = definition;
    }

    private void LoadFromDirectory(string path)
    {
        foreach (var file in Directory.EnumerateFiles(path, "*.json"))
        {
            try
            {
                var json = File.ReadAllText(file);
                var def = JsonSerializer.Deserialize<InjuryEffectDefinition>(json, JsonOptions);
                if (def is null)
                    throw new InvalidOperationException($"Deserialization returned null for '{file}'.");

                _definitions[def.SpeciesId] = def;

                System.Diagnostics.Debug.WriteLine(
                    $"InjuryEffectDefinitionService: Loaded species '{def.SpeciesId}' from '{file}'.");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Failed to load injury-effect definition from '{file}': {ex.Message}", ex);
            }
        }
    }
}

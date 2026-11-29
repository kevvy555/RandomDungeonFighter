using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>Saved scenario preset independent from fight reports.</summary>
public sealed class CombatScenarioPreset
{
    public string PresetName { get; set; } = string.Empty;
    public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;
    public CombatScenario Scenario { get; set; } = CombatScenario.CreateDefault();
}

/// <summary>Persists and loads scenario presets to isolated tool storage.</summary>
public sealed class CombatScenarioPresetStorage
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public IReadOnlyList<string> ListPresetFileNames()
    {
        CombatTestToolPaths.EnsureDirectoriesExist();
        if (!Directory.Exists(CombatTestToolPaths.PresetsDirectory))
            return Array.Empty<string>();

        return Directory.GetFiles(CombatTestToolPaths.PresetsDirectory, "*.json");
    }

    public void Save(CombatScenarioPreset preset, string? fileName = null)
    {
        ArgumentNullException.ThrowIfNull(preset);
        CombatTestToolPaths.EnsureDirectoriesExist();

        preset.SavedAtUtc = DateTime.UtcNow;
        var name = fileName ?? $"{CombatTestToolPaths.Slugify(preset.PresetName)}.json";
        if (!name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            name += ".json";

        var path = Path.Combine(CombatTestToolPaths.PresetsDirectory, name);
        var json = JsonSerializer.Serialize(preset, JsonOptions);
        File.WriteAllText(path, json);
    }

    public CombatScenarioPreset Load(string filePath)
    {
        var json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<CombatScenarioPreset>(json, JsonOptions)
               ?? throw new InvalidOperationException($"Failed to deserialize preset: {filePath}");
    }
}

using System;
using System.IO;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>Isolated storage paths for the combat test tool.</summary>
public static class CombatTestToolPaths
{
    public const string ToolFolderName = "CombatTestTool";

    public static string ToolRootDirectory =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RDF",
            ToolFolderName);

    public static string PresetsDirectory => Path.Combine(ToolRootDirectory, "Presets");

    public static string ReportsDirectory => Path.Combine(ToolRootDirectory, "Reports");

    public static void EnsureDirectoriesExist()
    {
        Directory.CreateDirectory(PresetsDirectory);
        Directory.CreateDirectory(ReportsDirectory);
    }

    public static string BuildReportFileName(string scenarioName, int seed, DateTime timestampUtc)
    {
        var slug = Slugify(scenarioName);
        return $"{slug}_{seed}_{timestampUtc:yyyyMMdd_HHmmss}.json";
    }

    public static string Slugify(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "scenario";

        var chars = value.Trim().ToLowerInvariant().ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            var c = chars[i];
            chars[i] = char.IsLetterOrDigit(c) ? c : '_';
        }

        return new string(chars).Trim('_');
    }
}

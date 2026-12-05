using MineIT.SubstanceSystem.Model;

namespace MineIT.SubstanceSystem.Content;

public static class SubstanceCatalogValidator
{
    public static IReadOnlyList<SubstanceContentIssue> Validate(SubstanceCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var issues = new List<SubstanceContentIssue>();

        if (catalog.Categories.Count != 75)
            Error(issues, $"Expected 75 substance categories but found {catalog.Categories.Count}.", "substance-categories.json");

        ValidateCount(catalog, ProgressionTier.P0, expected: 28, issues);
        ValidateCount(catalog, ProgressionTier.P1, expected: 47, issues);

        var rawCount = catalog.Categories.Values.Count(category => category.Origin == SubstanceOrigin.Raw);
        if (rawCount != 41)
            Error(issues, $"Expected 41 raw categories but found {rawCount}.", "substance-categories.json");

        var processedCount = catalog.Categories.Values.Count(category => category.Origin == SubstanceOrigin.Processed);
        if (processedCount != 34)
            Error(issues, $"Expected 34 processed categories but found {processedCount}.", "substance-categories.json");

        foreach (var category in catalog.Categories.Values)
        {
            if (category.Origin == SubstanceOrigin.Processed && category.CanSpawnInWorld)
                Error(issues, $"Processed category '{category.CategoryId}' cannot spawn in the world.", category.CategoryId.Value);

            if (!catalog.GenerationProfiles.TryGetValue(category.CategoryId, out var profile))
            {
                Error(issues, $"Category '{category.CategoryId}' has no generation profile.", category.CategoryId.Value);
                continue;
            }

            if (profile.ComponentArchetypes.Count == 0)
                Error(issues, $"Category '{category.CategoryId}' has an empty composition profile.", category.CategoryId.Value);

            if (profile.ComponentArchetypes[0] != category.DominantArchetype)
                Error(issues, $"Category '{category.CategoryId}' profile does not begin with its dominant archetype.", category.CategoryId.Value);

            if (category.ThermalBehaviour == ThermalBehaviour.ChangesState && category.ThermalRange is null)
                Error(issues, $"Changes-state category '{category.CategoryId}' requires a thermal range.", category.CategoryId.Value);
        }

        foreach (var archetype in Enum.GetValues<ElementArchetype>())
        {
            if (!catalog.Naming.TryGetValue(archetype, out var naming))
            {
                Error(issues, $"Archetype '{archetype}' has no naming definition.", "substance-naming.json");
                continue;
            }

            if (naming.Roots.Count == 0 || naming.Textures.Count == 0 || naming.Visuals.Count == 0)
                Error(issues, $"Archetype '{archetype}' has incomplete naming data.", "substance-naming.json");
        }

        foreach (var mapping in catalog.ProcessingMappings.Values)
        {
            if (!catalog.Categories.ContainsKey(mapping.SourceCategoryId))
                Error(issues, $"Processing mapping references unknown source '{mapping.SourceCategoryId}'.", "substance-processing.json");
            if (!catalog.Categories.TryGetValue(mapping.OutputCategoryId, out var output))
                Error(issues, $"Processing mapping references unknown output '{mapping.OutputCategoryId}'.", "substance-processing.json");
            else if (output.Origin != SubstanceOrigin.Processed)
                Error(issues, $"Processing output '{mapping.OutputCategoryId}' is not processed.", "substance-processing.json");
        }

        return issues;
    }

    private static void ValidateCount(
        SubstanceCatalog catalog,
        ProgressionTier tier,
        int expected,
        ICollection<SubstanceContentIssue> issues)
    {
        var actual = catalog.Categories.Values.Count(category => category.Tier == tier);
        if (actual != expected)
            Error(issues, $"Expected {expected} {tier} categories but found {actual}.", "substance-categories.json");
    }

    private static void Error(ICollection<SubstanceContentIssue> issues, string message, string path) =>
        issues.Add(new SubstanceContentIssue(SubstanceContentIssueSeverity.Error, message, path));
}

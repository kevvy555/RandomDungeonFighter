using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;

/// <summary>
/// Generates refined-metal ingot rewards on dungeon completion, scaled by difficulty.
/// </summary>
public static class IngotRewardGenerator
{
    /// <summary>
    /// Generates a list of reward materials and weights based on dungeon difficulty.
    /// Materials are drawn from all <see cref="MaterialCategory.RefinedMetal"/> definitions.
    /// </summary>
    public static List<(DefinitionId MaterialId, double WeightKg)> Generate(
        int difficulty,
        IDefinitionStore definitions,
        Random rng)
    {
        var results = new List<(DefinitionId, double)>();

        // Collect all RefinedMetal materials
        var eligible = new List<MaterialDef>();
        foreach (var mat in definitions.GetAllMaterials())
        {
            if (mat.Category == MaterialCategory.RefinedMetal)
                eligible.Add(mat);
        }

        if (eligible.Count == 0)
            return results;

        // Pick 1 to min(3, count) distinct material types
        var maxTypes = Math.Min(3, eligible.Count);
        var typeCount = rng.Next(1, maxTypes + 1);

        // Shuffle eligible list and take the first typeCount
        for (int i = eligible.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (eligible[i], eligible[j]) = (eligible[j], eligible[i]);
        }

        for (int i = 0; i < typeCount; i++)
        {
            var baseWeight = difficulty * 1.5;
            var variation = 0.5 + rng.NextDouble(); // 0.5 to 1.5
            var weight = Math.Max(1.0, baseWeight * variation);
            results.Add((eligible[i].Id, weight));
        }

        return results;
    }
}

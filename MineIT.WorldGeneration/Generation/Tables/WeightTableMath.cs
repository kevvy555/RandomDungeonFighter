using MineIT.WorldGeneration.Generation.Tables;

namespace MineIT.WorldGeneration.Generation.Tables;

public static class WeightTableMath
{
    public static WeightTable ApplyModifiers(
        WeightTable baseWeights,
        IReadOnlyDictionary<string, double> modifiers,
        double defaultModifier = 1d)
    {
        var scaled = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < baseWeights.Outcomes.Count; i++)
        {
            var outcome = baseWeights.Outcomes[i];
            var modifier = modifiers.TryGetValue(outcome, out var value) ? value : defaultModifier;
            scaled[outcome] = Math.Max(1, (int)Math.Round(baseWeights.Weights[i] * modifier));
        }

        return new WeightTable(scaled);
    }

    public static WeightTable ScaleOutcome(
        WeightTable baseWeights,
        string outcome,
        double multiplier)
    {
        var scaled = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < baseWeights.Outcomes.Count; i++)
        {
            var currentOutcome = baseWeights.Outcomes[i];
            var weight = baseWeights.Weights[i];
            if (string.Equals(currentOutcome, outcome, StringComparison.OrdinalIgnoreCase))
                weight = Math.Max(1, (int)Math.Round(weight * multiplier));

            scaled[currentOutcome] = weight;
        }

        return new WeightTable(scaled);
    }
}

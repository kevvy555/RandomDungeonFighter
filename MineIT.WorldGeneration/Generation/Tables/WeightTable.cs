namespace MineIT.WorldGeneration.Generation.Tables;

public sealed class WeightTable
{
    public WeightTable(IReadOnlyList<string> outcomes, IReadOnlyList<int> weights)
    {
        ArgumentNullException.ThrowIfNull(outcomes);
        ArgumentNullException.ThrowIfNull(weights);
        if (outcomes.Count != weights.Count)
            throw new ArgumentException("Outcome and weight counts must match.");

        Outcomes = outcomes;
        Weights = weights;
    }

    public WeightTable(IReadOnlyDictionary<string, int> weightsByOutcome)
    {
        ArgumentNullException.ThrowIfNull(weightsByOutcome);
        Outcomes = weightsByOutcome.Keys.ToArray();
        Weights = weightsByOutcome.Values.ToArray();
    }

    public IReadOnlyList<string> Outcomes { get; }

    public IReadOnlyList<int> Weights { get; }

    public int TotalWeight
    {
        get
        {
            var total = 0;
            foreach (var weight in Weights)
                total += weight;

            return total;
        }
    }
}

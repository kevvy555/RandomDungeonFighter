namespace MineIT.WorldGeneration.Survey;

/// <summary>
/// Stable physical feature-group identity for a forest stand, rock field, or lake.
/// Subtype/species/lithology are not part of this key.
/// </summary>
public readonly record struct FeatureGroupKey
{
    public const int GroupingVersion = 1;

    public required string Value { get; init; }

    public static FeatureGroupKey ForForestStand(string planetId, string anchorToken) =>
        new() { Value = $"feature-group:{planetId}:{GroupingVersion}:tree:{anchorToken}" };

    public static FeatureGroupKey ForRockField(string planetId, string anchorToken) =>
        new() { Value = $"feature-group:{planetId}:{GroupingVersion}:rock:{anchorToken}" };

    public static FeatureGroupKey ForLake(string planetId, string waterBodyToken) =>
        new() { Value = $"lake-group:{planetId}:{GroupingVersion}:{waterBodyToken}" };

    public override string ToString() => Value;
}

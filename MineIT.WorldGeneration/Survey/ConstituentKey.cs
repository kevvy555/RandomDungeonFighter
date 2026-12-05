namespace MineIT.WorldGeneration.Survey;

/// <summary>
/// Homogeneous Phase 1 constituent sentinel, or later species/lithology identity.
/// </summary>
public readonly record struct ConstituentKey
{
    public const string AssignmentVersion = "homogeneous-sentinel-v1";

    public required string Value { get; init; }

    public static ConstituentKey ForestSubtype(string subtypeName) =>
        new() { Value = $"constituent:forest-subtype:{subtypeName}" };

    public static ConstituentKey RockFieldDefault() =>
        new() { Value = "constituent:rock-field-default" };

    public static ConstituentKey BulkFluid() =>
        new() { Value = "constituent:bulk-fluid" };

    public override string ToString() => Value;
}

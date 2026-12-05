using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace MineIT.WorldGeneration.Survey;

/// <summary>
/// Quantized environmental band used for shared material identity across nearby sites.
/// </summary>
public readonly record struct MaterialContextFingerprint
{
    public const int QuantizationVersion = 1;

    public required string Value { get; init; }

    public static MaterialContextFingerprint ForForest(
        string forestSubtype,
        string biome,
        string moistureBand,
        string temperatureBand,
        string geologyProvince,
        int organicContextCellX,
        int organicContextCellZ)
    {
        var raw =
            $"forest|v{QuantizationVersion}|{forestSubtype}|{biome}|{moistureBand}|{temperatureBand}|{geologyProvince}|{organicContextCellX}:{organicContextCellZ}";
        return new() { Value = HashToken(raw) };
    }

    public static MaterialContextFingerprint ForRock(
        string geologyProvince,
        string landform,
        int lithologyContextCellX,
        int lithologyContextCellZ)
    {
        var raw =
            $"rock|v{QuantizationVersion}|{geologyProvince}|{landform}|{lithologyContextCellX}:{lithologyContextCellZ}";
        return new() { Value = HashToken(raw) };
    }

    /// <summary>New homogeneous rock fields use their canonical anchor, not the survey stop.</summary>
    public static MaterialContextFingerprint ForRockField(FeatureGroupKey group, string geologyProvince)
        => new() { Value = HashToken($"rock-field|v1|{group.Value}|{geologyProvince}") };

    public static MaterialContextFingerprint ForLake(
        string waterBodyKind,
        string geologyProvince,
        string hydrosphere,
        int basinContextCellX,
        int basinContextCellZ)
    {
        var raw =
            $"lake|v{QuantizationVersion}|{waterBodyKind}|{geologyProvince}|{hydrosphere}|{basinContextCellX}:{basinContextCellZ}";
        return new() { Value = HashToken(raw) };
    }

    public override string ToString() => Value;

    private static string HashToken(string raw)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes.AsSpan(0, 8)).ToLowerInvariant();
    }
}

/// <summary>
/// Shared material occurrence identity. Does not include FeatureGroupKey.
/// </summary>
public readonly record struct MaterialOccurrenceKey
{
    public required string Value { get; init; }

    public static MaterialOccurrenceKey Create(
        string planetId,
        ConstituentKey constituentKey,
        MaterialContextFingerprint materialContext)
    {
        var raw = $"{planetId}|{constituentKey.Value}|{materialContext.Value}|{ConstituentKey.AssignmentVersion}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return new() { Value = $"material:{Convert.ToHexString(bytes.AsSpan(0, 12)).ToLowerInvariant()}" };
    }

    public override string ToString() => Value;
}

/// <summary>
/// Surveyed site identity: physical group plus constituent.
/// </summary>
public readonly record struct SurveySiteKey
{
    public required string Value { get; init; }

    public static SurveySiteKey Create(FeatureGroupKey groupKey, ConstituentKey constituentKey) =>
        new() { Value = $"site:{groupKey.Value}|{constituentKey.Value}" };

    public override string ToString() => Value;
}

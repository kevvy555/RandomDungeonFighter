using System.Globalization;
using System.Text.Json.Serialization;

namespace MineIT.SubstanceSystem.Model;

public readonly record struct NormalizedValue
{
    [JsonConstructor]
    public NormalizedValue(double value)
    {
        if (!double.IsFinite(value) || value is < 0d or > 1d)
            throw new ArgumentOutOfRangeException(nameof(value), value, "A normalized value must be finite and between 0 and 1.");

        Value = value;
    }

    public double Value { get; }

    public static implicit operator double(NormalizedValue value) => value.Value;
}

public sealed record PropertyRange
{
    [JsonConstructor]
    public PropertyRange(double min, double max)
    {
        if (!double.IsFinite(min) || !double.IsFinite(max) || min is < 0d or > 1d || max is < 0d or > 1d)
            throw new ArgumentOutOfRangeException(nameof(min), "Property ranges must be finite and between 0 and 1.");
        if (min > max)
            throw new ArgumentException("Property range minimum cannot exceed its maximum.");

        Min = min;
        Max = max;
    }

    public double Min { get; }
    public double Max { get; }
}

public readonly record struct SubstanceId
{
    [JsonConstructor]
    public SubstanceId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }
    public override string ToString() => Value;
}

public readonly record struct SubstanceCategoryId
{
    [JsonConstructor]
    public SubstanceCategoryId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }
    public override string ToString() => Value;
}

public readonly record struct SectorKey
{
    public SectorKey(string planetId, int x, int z)
        : this(planetId, "Unknown", x, z)
    {
    }

    [JsonConstructor]
    public SectorKey(string planetId, string? faceId, int x, int z)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(planetId);
        PlanetId = planetId;
        FaceId = string.IsNullOrWhiteSpace(faceId) ? "Unknown" : faceId;
        X = x;
        Z = z;
    }

    public string PlanetId { get; }
    public string FaceId { get; }
    public int X { get; }
    public int Z { get; }
    public override string ToString() =>
        $"{PlanetId}:{FaceId}:{X.ToString(CultureInfo.InvariantCulture)}:{Z.ToString(CultureInfo.InvariantCulture)}";
}

public readonly record struct FeatureKey
{
    [JsonConstructor]
    public FeatureKey(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }
    public override string ToString() => Value;
}

public readonly record struct GenerationKey
{
    [JsonConstructor]
    public GenerationKey(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }
    public override string ToString() => Value;
}

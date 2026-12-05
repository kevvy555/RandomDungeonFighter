namespace MineIT.Content.Json.Dtos;

public sealed record ContentManifestDto
{
    public string ContentVersion { get; init; } = "0.0.0";
}

public sealed record PropertyRangeDto
{
    public double Min { get; init; }
    public double Max { get; init; }
}

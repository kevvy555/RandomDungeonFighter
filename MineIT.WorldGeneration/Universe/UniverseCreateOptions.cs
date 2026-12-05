namespace MineIT.WorldGeneration.Universe;

public sealed record UniverseCreateOptions
{
    public string? UniverseId { get; init; }

    public string? Name { get; init; }

    public string? AgeRange { get; init; }

    public string? SizeClass { get; init; }
}

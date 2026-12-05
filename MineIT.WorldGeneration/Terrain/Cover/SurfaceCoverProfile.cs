namespace MineIT.WorldGeneration.Terrain.Cover;

public readonly record struct SurfaceCoverLayer(string MaterialId, double ThicknessMeters);

public readonly record struct SurfaceCoverProfile(
    SurfaceCoverLayer[] Layers,
    double TotalThicknessMeters) : IEquatable<SurfaceCoverProfile>
{
    public static SurfaceCoverProfile Empty { get; } = new([], 0d);

    public bool Equals(SurfaceCoverProfile other) =>
        TotalThicknessMeters.Equals(other.TotalThicknessMeters)
        && Layers.AsSpan().SequenceEqual(other.Layers);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(TotalThicknessMeters);
        foreach (var layer in Layers)
            hash.Add(layer);
        return hash.ToHashCode();
    }
}

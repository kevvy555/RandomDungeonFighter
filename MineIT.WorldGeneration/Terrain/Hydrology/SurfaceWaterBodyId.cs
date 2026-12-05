using MineIT.WorldGeneration.Coordinates.CubeSphere;

namespace MineIT.WorldGeneration.Terrain.Hydrology;

/// <summary>
/// Opaque identity of one discrete surface water body within a planet generation.
/// </summary>
public readonly struct SurfaceWaterBodyId : IEquatable<SurfaceWaterBodyId>
{
    private const ulong FnvOffsetBasis = 14695981039346656037UL;
    private const ulong FnvPrime = 1099511628211UL;

    private readonly ulong _value;

    private SurfaceWaterBodyId(ulong value)
    {
        _value = value;
    }

    public static SurfaceWaterBodyId None => default;

    public bool IsNone => _value == 0UL;

    /// <summary>Opaque numeric identity used for persistence and feature-group keys.</summary>
    public ulong Value => _value;

    public static SurfaceWaterBodyId FromPersistedValue(ulong value) =>
        value == 0UL ? None : new SurfaceWaterBodyId(value);

    public override string ToString() => IsNone ? "none" : _value.ToString("x16");

    public bool Equals(SurfaceWaterBodyId other) => _value == other._value;

    public override bool Equals(object? obj) => obj is SurfaceWaterBodyId other && Equals(other);

    public override int GetHashCode() => _value.GetHashCode();

    public static bool operator ==(SurfaceWaterBodyId left, SurfaceWaterBodyId right) => left.Equals(right);

    public static bool operator !=(SurfaceWaterBodyId left, SurfaceWaterBodyId right) => !left.Equals(right);

    internal static SurfaceWaterBodyId FromRegionalHydrologyCell(
        string planetId,
        int generationVersion,
        CubeSphereFaceId face,
        int solveRegionX,
        int solveRegionZ,
        long globalCellX,
        long globalCellZ)
    {
        var hash = StartHash(planetId, generationVersion, domain: 1);
        hash = AddInt32(hash, (int)face);
        // Until guarded cross-region solving lands in M4, overlapping regional tiles are
        // independent authorities. Including the solve domain prevents two tiles that see
        // the same halo sink from assigning one identity to incompatible spill levels.
        hash = AddInt32(hash, solveRegionX);
        hash = AddInt32(hash, solveRegionZ);
        hash = AddInt64(hash, globalCellX);
        hash = AddInt64(hash, globalCellZ);
        return FromNonZeroHash(hash);
    }

    internal static SurfaceWaterBodyId FromFeatureBasin(
        string planetId,
        int generationVersion,
        CubeSphereFaceId face,
        long featureId)
    {
        var hash = StartHash(planetId, generationVersion, domain: 2);
        hash = AddInt32(hash, (int)face);
        hash = AddInt64(hash, featureId);
        return FromNonZeroHash(hash);
    }

    private static ulong StartHash(string planetId, int generationVersion, byte domain)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(planetId);

        var hash = AddByte(FnvOffsetBasis, domain);
        hash = AddInt32(hash, planetId.Length);
        foreach (var character in planetId)
        {
            hash = AddByte(hash, (byte)character);
            hash = AddByte(hash, (byte)(character >> 8));
        }

        return AddInt32(hash, generationVersion);
    }

    private static SurfaceWaterBodyId FromNonZeroHash(ulong hash) =>
        new(hash == 0UL ? 1UL : hash);

    private static ulong AddInt32(ulong hash, int value)
    {
        var bits = unchecked((uint)value);
        for (var shift = 0; shift < 32; shift += 8)
            hash = AddByte(hash, (byte)(bits >> shift));
        return hash;
    }

    private static ulong AddInt64(ulong hash, long value)
    {
        var bits = unchecked((ulong)value);
        for (var shift = 0; shift < 64; shift += 8)
            hash = AddByte(hash, (byte)(bits >> shift));
        return hash;
    }

    private static ulong AddByte(ulong hash, byte value) =>
        unchecked((hash ^ value) * FnvPrime);
}

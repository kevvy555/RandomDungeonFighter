using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MineIT.SubstanceSystem.Model;

namespace MineIT.SubstanceSystem.Generation;

public static class SubstanceGenerationVersion
{
    public const int Current = 2;
}

public static class StableSeedDerivation
{
    public static ulong Derive(params string[] parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var key = StableIdentity.CreateGenerationKey(parts);
        return StableIdentity.DeriveSeed(key, "stable-seed");
    }
}

internal static class StableIdentity
{
    public static GenerationKey CreateGenerationKey(params string[] parts) =>
        new(Convert.ToHexString(Hash(parts)).ToLowerInvariant());

    public static SubstanceId CreateSubstanceId(GenerationKey generationKey)
    {
        var hash = Hash([generationKey.Value, "substance-id"]);
        return new SubstanceId($"sub-{Convert.ToHexString(hash.AsSpan(0, 12)).ToLowerInvariant()}");
    }

    public static ulong DeriveSeed(GenerationKey generationKey, string streamName)
    {
        var hash = Hash([generationKey.Value, streamName]);
        return BinaryPrimitives.ReadUInt64LittleEndian(hash);
    }

    public static string UInt64(ulong value) => value.ToString(CultureInfo.InvariantCulture);

    private static byte[] Hash(IEnumerable<string> parts)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        foreach (var part in parts)
        {
            var bytes = Encoding.UTF8.GetBytes(part);
            writer.Write(bytes.Length);
            writer.Write(bytes);
        }

        writer.Flush();
        return SHA256.HashData(stream.GetBuffer().AsSpan(0, checked((int)stream.Length)));
    }
}

internal sealed class DeterministicRandom
{
    private ulong _state;

    public DeterministicRandom(ulong seed) => _state = seed;

    public ulong NextUInt64()
    {
        _state += 0x9E3779B97F4A7C15UL;
        var value = _state;
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }

    public int NextInt32(int exclusiveMaximum)
    {
        if (exclusiveMaximum <= 0)
            throw new ArgumentOutOfRangeException(nameof(exclusiveMaximum));

        return (int)(NextUInt64() % (uint)exclusiveMaximum);
    }

    public double NextDouble() => (NextUInt64() >> 11) * (1d / (1UL << 53));
}

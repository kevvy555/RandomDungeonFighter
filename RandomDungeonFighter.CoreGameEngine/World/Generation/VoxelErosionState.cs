using System;

namespace RandomDungeonFighter.CoreGameEngine.World.Generation;

/// <summary>
/// The side of the voxel where mining impact occurs.
/// </summary>
public enum VoxelErosionSide : byte
{
    North = 0,
    NorthEast = 1,
    East = 2,
    SouthEast = 3,
    South = 4,
    SouthWest = 5,
    West = 6,
    NorthWest = 7
}

/// <summary>
/// Selection strategy for generating erosion deltas.
/// </summary>
public enum ErosionOperationMode : byte
{
    FrontierOnly = 0,
    FrontierBiased = 1,
    InteriorAllowed = 2,
    InstantDestroy = 3
}

/// <summary>
/// Logical face used by erosion operations.
/// </summary>
public enum ErosionFace : byte
{
    Horizontal8 = 0,
    Top = 1,
    Bottom = 2
}

/// <summary>
/// Immutable request that describes one erosion operation.
/// </summary>
public readonly record struct ErosionOperationRequest(
    long AbsX,
    long AbsY,
    long AbsZ,
    double RemovedVolume,
    ErosionFace Face = ErosionFace.Horizontal8,
    ErosionOperationMode Mode = ErosionOperationMode.FrontierBiased,
    int MaxStamps = 16,
    bool Reverse = false,
    float? DirectionX = null,
    float? DirectionY = null);

/// <summary>
/// Result metadata from applying a packed erosion delta.
/// </summary>
public readonly record struct ErosionMaskMutationResult(
    bool Changed,
    int DeltaPixels);

/// <summary>
/// Packed exact erosion mask for a single voxel.
/// One bit per pixel (1 = removed/transparent, 0 = solid).
/// </summary>
public sealed class VoxelErosionState
{
    public int Width { get; set; }
    public int Height { get; set; }
    public int Revision { get; set; }
    public int RemovedPixelCount { get; set; }
    public byte[] MaskBits { get; set; } = [];

    public static int PackedByteCount(int width, int height)
    {
        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Mask dimensions must be positive.");
        var totalPixels = checked(width * height);
        return (totalPixels + 7) / 8;
    }

    public static bool IsRemoved(byte[] bits, int width, int x, int y)
    {
        var bitIndex = y * width + x;
        var byteIndex = bitIndex >> 3;
        var bitMask = (byte)(1 << (bitIndex & 7));
        return (bits[byteIndex] & bitMask) != 0;
    }

    public static bool SetRemoved(byte[] bits, int width, int x, int y)
    {
        var bitIndex = y * width + x;
        var byteIndex = bitIndex >> 3;
        var bitMask = (byte)(1 << (bitIndex & 7));
        var before = bits[byteIndex];
        bits[byteIndex] = (byte)(before | bitMask);
        return before != bits[byteIndex];
    }
}
